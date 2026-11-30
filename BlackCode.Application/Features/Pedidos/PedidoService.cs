using BlackCode.Application.Abstractions;
using BlackCode.Application.Features.Carrito;
using BlackCode.Domain.Catalogo;
using BlackCode.Domain.Common;
using BlackCode.Domain.Pedidos;
using Microsoft.EntityFrameworkCore;
namespace BlackCode.Application.Features.Pedidos;
public sealed class PedidoService(IAppDbContext db, IUsuarioActual usuario, ICarritoService carrito, IStockGateway stock, IPagoService pago, TimeProvider reloj) : IPedidoService
{
    private int UsuarioId => usuario.UsuarioId ?? throw new DomainException("Inicia sesión para continuar.");
    public async Task<int> ConfirmarAsync(EnvioDto envio, bool simularRechazo, string metodo = "tarjeta", string? referenciaManual = null) {
        var uid = UsuarioId;
        if (string.IsNullOrWhiteSpace(envio.Nombre) || envio.Nombre.Length > 120 || string.IsNullOrWhiteSpace(envio.Telefono) || envio.Telefono.Length > 20 ||
            string.IsNullOrWhiteSpace(envio.Direccion) || envio.Direccion.Length > 200 || string.IsNullOrWhiteSpace(envio.Distrito) || envio.Distrito.Length > 80 || envio.Referencia?.Length > 200)
            throw new DomainException("Completa correctamente los datos de envío.");
        await using var tx = await db.BeginTransactionAsync();
        // Eliminar el carrito dentro de la transacción actúa como reclamo exclusivo del checkout.
        // Un doble envío del formulario debe afectar cero filas y no duplicar el pedido.
        var compra = await carrito.ObtenerAsync(new(uid,null));
        if (compra.Lineas.Count == 0) throw new DomainException("Tu carrito está vacío.");
        if (compra.Lineas.Any(l => !l.Disponible || l.Cantidad < 1 || l.Cantidad > l.Stock)) throw new DomainException("Revisa la disponibilidad de los productos en tu carrito.");
        var eliminados = await db.Carritos.Where(c => c.UsuarioId == uid).ExecuteDeleteAsync();
        if (eliminados != 1) throw new DomainException("La compra ya fue procesada. Revisa tus pedidos.");
        foreach (var linea in compra.Lineas.OrderBy(l => l.VarianteId)) {
            if (!await db.Productos.AnyAsync(p => p.Id == linea.ProductoId && p.Estado == EstadoProducto.Publicado)
                || !await stock.IntentarDescontarAsync(linea.VarianteId,linea.Cantidad))
                throw new DomainException("El stock cambió. Revisa el carrito e inténtalo nuevamente.");
        }
        var resultado = await pago.ProcesarAsync(compra.Totales.Total, simularRechazo, metodo);
        if (!resultado.Aprobado && !resultado.EsPendiente) throw new DomainException("El pago no pudo completarse. Tu carrito y el stock se mantienen.");
        var now = reloj.GetUtcNow().UtcDateTime;
        var estadoPago = resultado.Aprobado ? EstadoPago.Aprobado : EstadoPago.Pendiente;
        var refFinal = !string.IsNullOrEmpty(referenciaManual) ? referenciaManual : resultado.Referencia;
        var pedido = new Pedido {
            Codigo = "BC-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(), UsuarioId = uid,
            Subtotal = compra.Totales.Subtotal - compra.Totales.Descuento, CostoEnvio = compra.Totales.Envio, Total = compra.Totales.Total,
            EnvioNombreCompleto = envio.Nombre.Trim(), EnvioTelefono = envio.Telefono.Trim(), EnvioDireccion = envio.Direccion.Trim(),
            EnvioDistrito = envio.Distrito.Trim(), EnvioReferencia = envio.Referencia?.Trim(), CreadoUtc = now,
            Items = compra.Lineas.Select(l => new ItemPedido { VarianteId = l.VarianteId, NombreProductoCopia = l.Nombre, TallaCopia = l.Talla,
                PrecioUnitario = l.Precio, Cantidad = l.Cantidad, TotalLinea = l.Total }).ToList(),
            Pago = new Pago { Metodo = resultado.Metodo, Estado = estadoPago, Monto = compra.Totales.Total, Referencia = refFinal, CreadoUtc = now }
        };
        if (resultado.Aprobado) pedido.CambiarEstado(EstadoPedido.Pagado,uid,now,"Pago aprobado");
        db.Pedidos.Add(pedido); await db.SaveChangesAsync(); await tx.CommitAsync(); return pedido.Id;
    }
    public async Task<IReadOnlyList<PedidoDto>> ListarAsync(bool administracion = false) {
        var uid = UsuarioId;
        if (administracion && !usuario.EsAdmin) throw new DomainException("Acceso restringido.");
        var query = db.Pedidos.AsNoTracking();
        if (!administracion) query = query.Where(p => p.UsuarioId == uid);
        return (await query.Include(p => p.Items).Include(p => p.Historial).Include(p => p.Pago).OrderByDescending(p => p.CreadoUtc).ToListAsync()).Select(p => Mapear(p)).ToList();
    }
    public async Task<PedidoDto?> ObtenerAsync(int id) {
        var uid = UsuarioId;
        var p = await db.Pedidos.AsNoTracking().Include(p => p.Items).Include(p => p.Historial).Include(p => p.Pago).SingleOrDefaultAsync(p => p.Id == id && (p.UsuarioId == uid || usuario.EsAdmin));
        if (p is null) return null;
        var varianteIds = p.Items.Select(i => i.VarianteId).ToList();
        var slugs = await db.VariantesProducto.AsNoTracking()
            .Where(v => varianteIds.Contains(v.Id))
            .Select(v => new { v.Id, v.Producto.Slug })
            .ToDictionaryAsync(x => x.Id, x => x.Slug);
        return Mapear(p, slugs);
    }
    public async Task CambiarEstadoAsync(int id, EstadoPedido estado, string? motivo = null, EstadoPedido? esperado = null) {
        if (!usuario.EsAdmin) throw new DomainException("Acceso restringido.");
        await using var tx = await db.BeginTransactionAsync();
        var pedido = await db.Pedidos.Include(p => p.Items).Include(p => p.Pago).SingleOrDefaultAsync(p => p.Id == id) ?? throw new DomainException("Pedido no encontrado.");
        if (esperado.HasValue && pedido.Estado != esperado.Value)
            throw new DomainException("El pedido ya cambió en otra ventana. Se muestra su estado actual; revisa antes de continuar.");
        if (pedido.Estado == estado) throw new DomainException("Esta acción ya se realizó. El pedido está actualizado.");
        if (estado == EstadoPedido.Cancelado && (string.IsNullOrWhiteSpace(motivo) || motivo.Trim().Length > 300))
            throw new DomainException("Indica el motivo de cancelación (hasta 300 caracteres).");
        var anterior = pedido.Estado;
        var now = reloj.GetUtcNow().UtcDateTime;
        pedido.CambiarEstado(estado,UsuarioId,now, estado == EstadoPedido.Cancelado ? motivo!.Trim() : null);
        // Comparación atómica del estado: evita dos cancelaciones y dos reposiciones simultáneas.
        var afectados = await db.Pedidos.Where(p => p.Id == id && p.Estado == anterior).ExecuteUpdateAsync(s => s.SetProperty(p => p.Estado,estado));
        if (afectados != 1) throw new DomainException("Otro administrador actualizó el pedido. Recarga la página.");
        // Sincronizar el pago pendiente con la decisión del administrador.
        if (pedido.Pago?.Estado == EstadoPago.Pendiente) {
            pedido.Pago.Estado = estado == EstadoPedido.Pagado ? EstadoPago.Aprobado : EstadoPago.Rechazado;
        }
        if (estado == EstadoPedido.Cancelado)
            foreach (var item in pedido.Items.OrderBy(i => i.VarianteId)) await stock.RestituirAsync(item.VarianteId,item.Cantidad);
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }
    public async Task CancelarPorClienteAsync(int id) {
        var uid = UsuarioId;
        await using var tx = await db.BeginTransactionAsync();
        var pedido = await db.Pedidos.Include(p => p.Items).Include(p => p.Pago)
            .SingleOrDefaultAsync(p => p.Id == id && p.UsuarioId == uid)
            ?? throw new DomainException("Pedido no encontrado.");
        if (pedido.Estado != EstadoPedido.PendientePago)
            throw new DomainException("Solo puedes cancelar pedidos pendientes de pago.");
        var now = reloj.GetUtcNow().UtcDateTime;
        pedido.CambiarEstado(EstadoPedido.Cancelado, uid, now, "Cancelado por el cliente");
        // Comparación atómica: evita doble cancelación simultánea.
        var afectados = await db.Pedidos.Where(p => p.Id == id && p.Estado == EstadoPedido.PendientePago)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Estado, EstadoPedido.Cancelado));
        if (afectados != 1) throw new DomainException("El pedido ya fue procesado. Recarga la página.");
        if (pedido.Pago?.Estado == EstadoPago.Pendiente)
            pedido.Pago.Estado = EstadoPago.Rechazado;
        foreach (var item in pedido.Items.OrderBy(i => i.VarianteId))
            await stock.RestituirAsync(item.VarianteId, item.Cantidad);
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }
    public async Task<EnvioDto?> ObtenerUltimoEnvioAsync() {
        var uid=usuario.UsuarioId;
        if(uid is null) return null;
        var ultimo=await db.Pedidos.AsNoTracking().Where(p=>p.UsuarioId==uid.Value).OrderByDescending(p=>p.CreadoUtc)
            .Select(p=>new EnvioDto(p.EnvioNombreCompleto,p.EnvioTelefono,p.EnvioDireccion,p.EnvioDistrito,p.EnvioReferencia))
            .FirstOrDefaultAsync();
        if(ultimo is not null) return ultimo;
        var telefono=await db.Usuarios.AsNoTracking().Where(u=>u.Id==uid.Value).Select(u=>u.Telefono).FirstOrDefaultAsync();
        return telefono is not null ? new EnvioDto("",telefono,"","",null) : null;
    }
    private static PedidoDto Mapear(Pedido p, IReadOnlyDictionary<int, string>? slugs = null) => new(
        p.Id, p.Codigo, p.EnvioNombreCompleto, "", p.Estado, p.Subtotal, p.CostoEnvio, p.Total, p.CreadoUtc, p.EnvioDireccion, p.EnvioDistrito,
        p.Items.Select(i => new LineaPedidoDto(i.NombreProductoCopia, i.TallaCopia, i.PrecioUnitario, i.Cantidad, i.TotalLinea, slugs?.GetValueOrDefault(i.VarianteId))).ToList(),
        p.Historial.OrderBy(h => h.CambiadoUtc).Select(h => new HistorialDto(h.EstadoNuevo.ToString(), h.CambiadoUtc, h.Nota)).ToList(),
        p.Pago?.Metodo, p.Pago?.Estado, p.Pago?.Referencia);
}
