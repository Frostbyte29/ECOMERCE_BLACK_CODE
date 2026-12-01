using BlackCode.Application.Abstractions;
using BlackCode.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace BlackCode.Application.Features.Cuenta;

/// <summary>Consulta exclusivamente el resumen personal del cliente autenticado.</summary>
public sealed class ResumenCuentaService(IAppDbContext db, IUsuarioActual usuario) : IResumenCuentaService
{
    public async Task<ResumenCuentaDto?> ObtenerAsync(CancellationToken ct = default)
    {
        if (!usuario.EstaAutenticado || usuario.EsAdmin || usuario.UsuarioId is not int id)
            throw new DomainException("Inicia sesión como cliente para ver tu cuenta.");

        var datos = await db.Usuarios.AsNoTracking().Where(u => u.Id == id && u.Activo)
            .Select(u => new { u.NombreCompleto, u.Correo }).SingleOrDefaultAsync(ct);
        if (datos is null) return null;

        var pedidos = db.Pedidos.AsNoTracking().Where(p => p.UsuarioId == id);
        var cantidad = await pedidos.CountAsync(ct);
        var favoritos = await db.Favoritos.CountAsync(f => f.UsuarioId == id, ct);
        var direcciones = await db.DireccionesGuardadas.CountAsync(d => d.UsuarioId == id, ct);
        // Se limita antes de cargar líneas; los nombres e importes conservan la copia de la compra.
        var recientes = await pedidos.OrderByDescending(p => p.CreadoUtc).ThenByDescending(p => p.Id)
            .Take(3).Include(p => p.Items).ToListAsync(ct);
        var variantes = recientes.SelectMany(p => p.Items).Select(i => i.VarianteId).Distinct().ToArray();
        var imagenes = await db.VariantesProducto.AsNoTracking().Where(v => variantes.Contains(v.Id))
            .Select(v => new { v.Id, Imagen = v.Producto.Imagenes.OrderBy(i => i.Orden).ThenBy(i => i.Id)
                .Select(i => i.Url).FirstOrDefault() }).ToDictionaryAsync(v => v.Id, v => v.Imagen, ct);
        var lista = recientes.Select(p => {
            var primero = p.Items.OrderBy(i => i.Id).FirstOrDefault();
            return new PedidoRecienteDto(p.Id, p.Codigo, p.CreadoUtc, p.Estado, p.Total,
                primero?.NombreProductoCopia ?? "Pedido", p.Items.Sum(i => i.Cantidad),
                primero is null ? null : imagenes.GetValueOrDefault(primero.VarianteId));
        }).ToList();
        return new(datos.NombreCompleto, datos.Correo, cantidad, favoritos, direcciones, lista);
    }
}
