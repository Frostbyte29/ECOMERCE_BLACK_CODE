using System.ComponentModel.DataAnnotations;
namespace BlackCode.Web.Models;

public record VentaPanelViewModel(int Id, string Codigo, string Cliente, DateTime Fecha, decimal Total, string Estado);
public record StockPanelViewModel(int Id, string Nombre, string Imagen, string Talla, int Stock);
public record MesPanelViewModel(string Mes, decimal Total);
public record ResumenPanelViewModel(decimal VentasMes, int PorAtender, int Clientes, int ProductosActivos,
    IReadOnlyList<StockPanelViewModel> StockBajo, IReadOnlyList<VentaPanelViewModel> Recientes, IReadOnlyList<MesPanelViewModel> Meses);
public record PedidosPanelViewModel(IReadOnlyList<PedidoViewModel> Pedidos, string? Estado, string? Buscar);
public record ProductosPanelViewModel(IReadOnlyList<ProductoEdicionViewModel> Productos, string? Buscar, string? Publicacion, string? Stock);
public class CatalogosPanelViewModel
{
    public string Tipo { get; set; } = "categorias";
    public IReadOnlyList<CatalogoFilaViewModel> Filas { get; set; } = [];
    public CatalogoFormularioViewModel Formulario { get; set; } = new();
    public bool AbrirModal { get; set; }
}
public record CatalogoFilaViewModel(int Id,string Nombre,string? Detalle,string? Slug,bool Activo);
public class CatalogoFormularioViewModel
{
    public int Id { get; set; }
    [Required, StringLength(60)] public string Nombre { get; set; } = "";
    [StringLength(250)] public string? Detalle { get; set; }
    [StringLength(80)] public string? Slug { get; set; }
    public bool Activo { get; set; } = true;
}
public class ConfiguracionPanelViewModel
{
    [Range(typeof(decimal),"0","10000")] public decimal CostoEnvio { get; set; }
    [Range(typeof(decimal),"0","999999")] public decimal UmbralGratis { get; set; }
    [Required, StringLength(120)] public string PlazoDias { get; set; } = "";
    [Required, StringLength(120)] public string PlazoCambios { get; set; } = "";
    [StringLength(160)] public string? Mensaje1 { get; set; }
    [StringLength(160)] public string? Mensaje2 { get; set; }
    [StringLength(160)] public string? Mensaje3 { get; set; }
    [RegularExpression(@"[0-9]{9,15}")] public string? WhatsApp { get; set; }
    [StringLength(300)] public string? Instagram { get; set; }
    [StringLength(300)] public string? Tiktok { get; set; }
    [StringLength(300)] public string? Facebook { get; set; }
}
public record ReportesPanelViewModel(DateOnly Desde, DateOnly Hasta, IReadOnlyList<VentaPanelViewModel> Ventas);
