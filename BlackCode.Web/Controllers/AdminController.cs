using BlackCode.Application.Features.Administracion;
using BlackCode.Application.Features.Pedidos;
using BlackCode.Domain.Common;
using BlackCode.Domain.Pedidos;
using BlackCode.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace BlackCode.Web.Controllers;

[Authorize(Roles="Admin")]
public sealed class AdminController(IAdministracionService admin, IPedidoService pedidos, IReporteService reportes,
    IEdicionProductoService edicion, IResumenAdminService resumen, IReporteVentasService ventas, TimeProvider reloj) : Controller
{
    public async Task<IActionResult> Index() {
        var d = await resumen.ObtenerAsync();
        return View(new ResumenPanelViewModel(d.VentasMes,d.PorAtender,d.Clientes,d.ProductosActivos,
            d.StockBajo.Select(p => new StockPanelViewModel(p.Id,p.Nombre,p.Imagen,p.Talla,p.Stock)).ToList(),
            d.Recientes.Select(Venta).ToList(),d.Meses.Select(m => new MesPanelViewModel(m.Mes,m.Total)).ToList()));
    }
    public async Task<IActionResult> Productos(string? buscar, string? publicacion, string? stock) {
        var d = await admin.ConsultarAsync();
        var lista = d.Lista.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(buscar)) lista = lista.Where(p => p.Nombre.Contains(buscar,StringComparison.OrdinalIgnoreCase) || p.Slug.Contains(buscar,StringComparison.OrdinalIgnoreCase));
        if (publicacion == "publicado") lista = lista.Where(p => p.Publicado);
        if (publicacion == "retirado") lista = lista.Where(p => !p.Publicado);
        if (stock == "sin") lista = lista.Where(p => p.Variantes.Where(v => v.Activo).Sum(v => v.Stock) == 0);
        if (stock == "bajo") lista = lista.Where(p => p.Variantes.Any(v => v.Activo && v.Stock <= 5));
        return View(new ProductosPanelViewModel(lista.Select(TiendaMapper.Edicion).ToList(),buscar,publicacion,stock));
    }
    [HttpGet] public async Task<IActionResult> Producto(int id=0) {
        var datos=await admin.ConsultarAsync();
        var dto=datos.Lista.SingleOrDefault(p => p.Id==id);
        if(id!=0 && dto is null) return NotFound();
        var model=dto is null ? new ProductoEdicionViewModel() : TiendaMapper.Edicion(dto); Opciones(model,datos); return View(model);
    }
    [HttpPost, RequestSizeLimit(32 * 1024 * 1024), RequestFormLimits(MultipartBodyLengthLimit = 32 * 1024 * 1024)]
    public async Task<IActionResult> Producto(ProductoEdicionViewModel model) {
        if (model.Id == 0 && model.ArchivosImagen.Count == 0) ModelState.AddModelError("ArchivosImagen","Selecciona al menos una fotografía del nuevo producto.");
        if (ModelState.IsValid) {
            var streams = new List<Stream>();
            try {
                var archivos = model.ArchivosImagen.Select(f => { var s=f.OpenReadStream(); streams.Add(s); return new ArchivoImagenDto(s,f.FileName); }).ToList();
                await edicion.GuardarGaleriaAsync(new(model.Id,model.Nombre,model.Slug,model.Descripcion,model.Precio,model.CategoriaId,model.ColorId,model.MaterialId,
                    model.Publicado,model.Destacado,model.Imagen,model.Variantes.Select(v => new VarianteEdicionDto(v.Id,v.Talla,v.Stock,v.Activo)).ToList(),model.Imagenes), archivos);
                TempData["Exito"]="Producto guardado."; return RedirectToAction(nameof(Productos));
            } catch(DomainException ex) { ModelState.AddModelError("",ex.Message); }
            finally { foreach(var s in streams) s.Dispose(); }
        }
        Opciones(model,await admin.ConsultarAsync()); return View(model);
    }
    [HttpPost] public async Task<IActionResult> Eliminar(int id) {
        try { await admin.EliminarAsync(id); TempData["Exito"]="Producto retirado. Se conservan su stock e historial."; }
        catch(DomainException ex) { TempData["Error"]=ex.Message; }
        return RedirectToAction(nameof(Productos));
    }
    public async Task<IActionResult> Pedidos(string? estado, string? buscar) {
        var lista=(await pedidos.ListarAsync(true)).AsEnumerable();
        if (!string.IsNullOrWhiteSpace(estado)) {
            if (!Enum.TryParse<EstadoPedido>(estado,out var filtro) || !Enum.IsDefined(filtro)) return BadRequest();
            lista=lista.Where(p => p.Estado==filtro);
        }
        if (!string.IsNullOrWhiteSpace(buscar)) lista=lista.Where(p => p.Codigo.Contains(buscar,StringComparison.OrdinalIgnoreCase) || p.Cliente.Contains(buscar,StringComparison.OrdinalIgnoreCase));
        return View(new PedidosPanelViewModel(lista.Select(TiendaMapper.Pedido).ToList(),estado,buscar));
    }
    public async Task<IActionResult> Pedido(int id) {
        var pedido=await pedidos.ObtenerAsync(id);
        return pedido is null ? NotFound() : View(TiendaMapper.Pedido(pedido));
    }
    [HttpPost] public async Task<IActionResult> Estado(int id,string estado,string? motivo,string? esperado) {
        try {
            if(!Enum.TryParse<EstadoPedido>(estado,out var valor) || !Enum.IsDefined(valor) ||
                !Enum.TryParse<EstadoPedido>(esperado,out var anterior) || !Enum.IsDefined(anterior)) throw new DomainException("Estado inválido. Recarga el pedido.");
            await pedidos.CambiarEstadoAsync(id,valor,motivo,anterior); TempData["Exito"]="Estado actualizado.";
        } catch(DomainException ex) { TempData["Error"]=ex.Message; }
        return RedirectToAction(nameof(Pedido),new {id});
    }
    public async Task<IActionResult> Reportes(DateOnly? desde,DateOnly? hasta) {
        var hoy=DateOnly.FromDateTime(reloj.GetUtcNow().UtcDateTime.AddHours(-5));
        var inicio=desde ?? new DateOnly(hoy.Year,hoy.Month,1); var fin=hasta ?? hoy;
        if (!ModelState.IsValid) { inicio=new(hoy.Year,hoy.Month,1); fin=hoy; ModelState.AddModelError("","Escribe fechas válidas."); }
        IReadOnlyList<VentaPanelViewModel> lista=[];
        try { lista=(await resumen.VentasAsync(inicio,fin)).Select(Venta).ToList(); }
        catch(DomainException ex) { ModelState.AddModelError("",ex.Message); }
        return View(new ReportesPanelViewModel(inicio,fin,lista));
    }
    public async Task<IActionResult> ExportarVentas(DateOnly desde,DateOnly hasta) {
        try { if (!ModelState.IsValid) throw new DomainException("Fechas inválidas."); var a=await ventas.ExportarAsync(desde,hasta); return File(a.Contenido,a.ContentType,a.NombreArchivo); }
        catch(DomainException ex) { TempData["Error"]=ex.Message; return RedirectToAction(nameof(Reportes)); }
    }
    public async Task<IActionResult> Reporte(string formato="csv") {
        try { var a=await reportes.ProductosAsync(formato); return File(a.Contenido,a.ContentType,a.NombreArchivo); }
        catch(DomainException ex) { TempData["Error"]=ex.Message; return RedirectToAction(nameof(Productos)); }
    }
    private static VentaPanelViewModel Venta(VentaAdminDto p) => new(p.Id,p.Codigo,p.Cliente,p.Fecha,p.Total,p.Estado.ToString());
    private static void Opciones(ProductoEdicionViewModel m,AdministracionDto d) {
        m.Categorias=d.Categorias.Select(o=>new OpcionViewModel(o.Id,o.Nombre)).ToList();
        m.Colores=d.Colores.Select(o=>new OpcionViewModel(o.Id,o.Nombre)).ToList();
        m.Materiales=d.Materiales.Select(o=>new OpcionViewModel(o.Id,o.Nombre)).ToList();
    }
}
