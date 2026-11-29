using BlackCode.Domain.Pedidos;

namespace BlackCode.Application.Features.Cuenta;

public record PedidoRecienteDto(int Id, string Codigo, DateTime Fecha, EstadoPedido Estado,
    decimal Total, string Producto, int Unidades, string? Imagen);
public record ResumenCuentaDto(string NombreCompleto, string Correo, int Pedidos, int Favoritos,
    int Direcciones, IReadOnlyList<PedidoRecienteDto> Recientes);

public interface IResumenCuentaService
{
    Task<ResumenCuentaDto?> ObtenerAsync(CancellationToken ct = default);
}
