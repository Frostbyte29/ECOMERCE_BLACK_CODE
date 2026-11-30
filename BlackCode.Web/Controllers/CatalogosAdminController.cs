using BlackCode.Application.Features.Administracion;
using BlackCode.Domain.Common;
using BlackCode.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace BlackCode.Web.Controllers;

// SRP: presenta los catálogos y sus formularios modales.
[Authorize(Roles = "Admin"), Route("Admin/Categorias")]
public sealed class CatalogosAdminController(ICatalogosAdminService catalogos) : Controller
{
    [HttpGet] public async Task<IActionResult> Index(string tipo = "categorias")
    {
        try { return View(await Modelo(tipo)); }
        catch (DomainException) { return NotFound(); }
    }
    [HttpPost("Guardar")]
    public async Task<IActionResult> Guardar(string tipo, [Bind(Prefix = "Formulario")] CatalogoFormularioViewModel formulario)
    {
        if (ModelState.IsValid)
        {
            try {
                await catalogos.GuardarAsync(tipo,new(formulario.Id,formulario.Nombre,formulario.Detalle,formulario.Slug,formulario.Activo));
                TempData["Exito"] = "Registro guardado."; return RedirectToAction(nameof(Index),new { tipo });
            } catch (DomainException ex) { ModelState.AddModelError("",ex.Message); }
        }
        try { var model = await Modelo(tipo); model.Formulario = formulario; model.AbrirModal = true; return View("Index",model); }
        catch (DomainException) { return BadRequest(); }
    }
    [HttpPost("Eliminar")]
    public async Task<IActionResult> Eliminar(string tipo, int id)
    {
        try { await catalogos.EliminarAsync(tipo,id); TempData["Exito"] = "Registro eliminado."; }
        catch (DomainException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index),new { tipo });
    }
    private async Task<CatalogosPanelViewModel> Modelo(string tipo) => new() { Tipo = tipo,
        Filas = (await catalogos.ListarAsync(tipo)).Select(c => new CatalogoFilaViewModel(c.Id,c.Nombre,c.Detalle,c.Slug,c.Activo)).ToList() };
}
