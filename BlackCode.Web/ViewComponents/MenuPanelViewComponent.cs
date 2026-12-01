using Microsoft.AspNetCore.Mvc;

namespace BlackCode.Web.ViewComponents;

/// <summary>
/// SRP: provee la lista estática de módulos del panel como datos, sin HTML.
/// OCP: agregar un módulo futuro = nueva entrada en la lista, sin tocar el layout.
/// </summary>
public sealed class MenuPanelViewComponent : ViewComponent
{
    private static readonly IReadOnlyList<ModuloPanel> Modulos =
    [
        new("Resumen", "Admin", "", "Index"),
        new("Productos", "Admin", "", "Productos"),
        new("Categorías", "CatalogosAdmin", "", "Index"),
        new("Pedidos", "Admin", "", "Pedidos"),
        new("Clientes", "Clientes", "Admin", "Index"),
        new("Reportes", "Admin", "", "Reportes"),
        new("Configuración", "ConfiguracionAdmin", "", "Index"),
    ];

    public IViewComponentResult Invoke() => View(Modulos);
}

public sealed record ModuloPanel(string Nombre, string Controlador, string Area, string Accion = "Index");
