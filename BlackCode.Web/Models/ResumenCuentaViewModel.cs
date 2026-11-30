namespace BlackCode.Web.Models;

public record PedidoRecienteViewModel(int Id, string Codigo, DateTime Fecha, string Estado,
    decimal Total, string Producto, int Unidades, string? Imagen);
public record ResumenCuentaViewModel(string NombreCompleto, string Correo, int Pedidos,
    int Favoritos, int Direcciones, IReadOnlyList<PedidoRecienteViewModel> Recientes, bool TieneFoto = false)
{
    public string PrimerNombre => NombreCompleto.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "Cliente";
    public string Iniciales => string.Concat(NombreCompleto.Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Take(2).Select(n => n[..1].ToUpperInvariant()));
}
