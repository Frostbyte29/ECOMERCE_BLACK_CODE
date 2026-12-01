using BlackCode.Application.Features.Autenticacion;
using BlackCode.Application.Features.Clientes;
using BlackCode.Application.Features.Configuracion;
using BlackCode.Application.Features.Cuenta;
using BlackCode.Application.Features.Catalogo;
using BlackCode.Application.Features.Carrito;
using BlackCode.Application.Features.Pedidos;
using BlackCode.Application.Features.Administracion;
using BlackCode.Application.Features.Favoritos;
using BlackCode.Application.Features.Direcciones;
using BlackCode.Application.Features.Resenas;
using BlackCode.Application.Features.Seguimiento;
using BlackCode.Application.Features.Reclamos;
using Microsoft.Extensions.DependencyInjection;

namespace BlackCode.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Aquí se registran los servicios de cada funcionalidad (una línea por servicio).
    /// Ejemplo: services.AddScoped&lt;ICatalogoService, CatalogoService&gt;();
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IResumenAdminService, ResumenAdminService>();
        services.AddScoped<IReporteVentasService, ReporteVentasService>();
        services.AddScoped<ICatalogosAdminService, CatalogosAdminService>();
        services.AddScoped<IEditorCatalogo, EditorCategorias>();
        services.AddScoped<IEditorCatalogo, EditorMateriales>();
        services.AddScoped<IEditorCatalogo, EditorColores>();
        services.AddScoped<IConfiguracionAdminService, ConfiguracionAdminService>();
        // Features/Configuracion
        services.AddScoped<IPoliticaComercialService, PoliticaComercialService>();

        // Features/Favoritos, Direcciones, Resenas, Seguimiento, Reclamos
        services.AddScoped<IFavoritosService, FavoritosService>();
        services.AddScoped<IDireccionService, DireccionService>();
        services.AddScoped<IResenaService, ResenaService>();
        services.AddScoped<ISeguimientoService, SeguimientoService>();
        services.AddScoped<IReclamosService, ReclamosService>();

        // Features/Autenticacion
        services.AddScoped<IAutenticacionService, AutenticacionService>();

        // Features/Cuenta
        services.AddScoped<ICuentaService, CuentaService>();
        services.AddScoped<IResumenCuentaService, ResumenCuentaService>();
        services.AddScoped<IFotoPerfilService, FotoPerfilService>();

        // Features/Clientes
        services.AddScoped<IGestionClientesService, GestionClientesService>();

        services.AddScoped<ICatalogoService, CatalogoService>();
        services.AddSingleton<IFiltroProducto, FiltroTexto>();
        services.AddSingleton<IFiltroProducto, FiltroCategoria>();
        services.AddSingleton<IFiltroProducto, FiltroColor>();
        services.AddSingleton<IFiltroProducto, FiltroPrecio>();
        services.AddSingleton<IFiltroProducto, FiltroTalla>();
        services.AddSingleton<IFiltroProducto, FiltroMaterial>();
        services.AddScoped<ICarritoService, CarritoService>();
        services.AddScoped<ICalculoCarritoService, CalculoCarritoService>();
        services.AddSingleton<IReglaDescuento, SinDescuento>();
        services.AddSingleton<IMetodoPago, PagoTarjetaSimulado>();
        services.AddSingleton<IMetodoPago, PagoYapeSimulado>();
        services.AddSingleton<IMetodoPago, PagoPlinSimulado>();
        services.AddSingleton<IMetodoPago, PagoTransferenciaSimulado>();
        services.AddScoped<IPagoService, PagoService>();
        services.AddSingleton<INotificacionPedidoService, NotificacionPedidoService>();
        services.AddScoped<IPedidoService, PedidoService>();
        services.AddScoped<IAdministracionService, AdministracionService>();
        services.AddScoped<IImagenProductoService, ImagenProductoService>();
        services.AddSingleton<IFormatoImagenProducto, FormatoImagenJpeg>();
        services.AddSingleton<IFormatoImagenProducto, FormatoImagenPng>();
        services.AddSingleton<IFormatoImagenProducto, FormatoImagenWebp>();
        services.AddScoped<IEdicionProductoService, EdicionProductoService>();
        services.AddScoped<IInventarioService, InventarioService>();
        services.AddScoped<IReporteService, ReporteService>();
        services.AddSingleton<IExportadorReporte, ExportadorCsv>();
        services.AddSingleton<IExportadorReporte, ExportadorJson>();
        return services;
    }
}
