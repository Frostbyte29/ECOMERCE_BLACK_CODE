using BlackCode.Application.Abstractions;
using BlackCode.Domain.Catalogo;
using BlackCode.Domain.Common;
using BlackCode.Domain.Pedidos;
using BlackCode.Domain.Usuarios;
using Microsoft.EntityFrameworkCore;

namespace BlackCode.Application.Features.Administracion;

public record VentaAdminDto(int Id, string Codigo, string Cliente, DateTime Fecha, decimal Total, EstadoPedido Estado);
public record StockAdminDto(int Id, string Nombre, string Imagen, string Talla, int Stock);
public record ResumenAdminDto(decimal VentasMes, int PorAtender, int Clientes, int ProductosActivos,
    IReadOnlyList<StockAdminDto> StockBajo, IReadOnlyList<VentaAdminDto> Recientes, IReadOnlyList<MesVentaDto> Meses);
public record MesVentaDto(string Mes, decimal Total);
public interface IResumenAdminService
{
    Task<ResumenAdminDto> ObtenerAsync();
    Task<IReadOnlyList<VentaAdminDto>> VentasAsync(DateOnly desde, DateOnly hasta);
}

// SRP: consultas de ventas y resumen; las fechas del negocio se interpretan en Lima.
public sealed class ResumenAdminService(IAppDbContext db, IUsuarioActual usuario, TimeProvider reloj) : IResumenAdminService
{
    private void Verificar() { if (!usuario.EsAdmin) throw new DomainException("Acceso restringido."); }
    public async Task<IReadOnlyList<VentaAdminDto>> VentasAsync(DateOnly desde, DateOnly hasta)
    {
        Verificar();
        if (desde > hasta || hasta.DayNumber - desde.DayNumber > 366 || hasta.Year >= 9999)
            throw new DomainException("Elige un rango válido de hasta un año.");
        var inicio = DateTime.SpecifyKind(desde.ToDateTime(TimeOnly.MinValue).AddHours(5), DateTimeKind.Utc);
        var fin = DateTime.SpecifyKind(hasta.AddDays(1).ToDateTime(TimeOnly.MinValue).AddHours(5), DateTimeKind.Utc);
        return await db.Pedidos.AsNoTracking().Where(p => p.CreadoUtc >= inicio && p.CreadoUtc < fin &&
            p.Pago != null && p.Pago.Estado == EstadoPago.Aprobado && p.Estado != EstadoPedido.Cancelado)
            .OrderByDescending(p => p.CreadoUtc)
            .Select(p => new VentaAdminDto(p.Id, p.Codigo, p.EnvioNombreCompleto, p.CreadoUtc, p.Total, p.Estado)).ToListAsync();
    }
    public async Task<ResumenAdminDto> ObtenerAsync()
    {
        Verificar();
        var hoy = DateOnly.FromDateTime(reloj.GetUtcNow().UtcDateTime.AddHours(-5));
        var mes = new DateOnly(hoy.Year, hoy.Month, 1);
        var ventas = await VentasAsync(mes.AddMonths(-11), hoy);
        var meses = Enumerable.Range(-11, 12).Select(n => mes.AddMonths(n)).Select(m => new MesVentaDto(
            m.ToString("MMM yy", System.Globalization.CultureInfo.GetCultureInfo("es-PE")),
            ventas.Where(v => v.Fecha.AddHours(-5).Year == m.Year && v.Fecha.AddHours(-5).Month == m.Month).Sum(v => v.Total))).ToList();
        var stock = await db.VariantesProducto.AsNoTracking().Where(v => v.Activo && v.Stock <= 5 && v.Producto.Estado == EstadoProducto.Publicado)
            .OrderBy(v => v.Stock).ThenBy(v => v.Producto.Nombre).Take(8)
            .Select(v => new StockAdminDto(v.ProductoId, v.Producto.Nombre,
                v.Producto.Imagenes.OrderBy(i => i.Orden).Select(i => i.Url).FirstOrDefault() ?? "", v.Talla, v.Stock)).ToListAsync();
        var recientes = await db.Pedidos.AsNoTracking().OrderByDescending(p => p.CreadoUtc).Take(6)
            .Select(p => new VentaAdminDto(p.Id,p.Codigo,p.EnvioNombreCompleto,p.CreadoUtc,p.Total,p.Estado)).ToListAsync();
        return new(meses.Last().Total,
            await db.Pedidos.CountAsync(p => p.Estado == EstadoPedido.PendientePago || p.Estado == EstadoPedido.Pagado || p.Estado == EstadoPedido.EnPreparacion),
            await db.Usuarios.CountAsync(u => u.Rol == RolUsuario.Cliente),
            await db.Productos.CountAsync(p => p.Estado == EstadoProducto.Publicado), stock, recientes, meses);
    }
}
