using BlackCode.Application.Features.Configuracion;
using BlackCode.Domain.Common;
using BlackCode.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace BlackCode.Web.Controllers;

// SRP: formulario de configuración comercial del panel.
[Authorize(Roles = "Admin"), Route("Admin/Configuracion")]
public sealed class ConfiguracionAdminController(IPoliticaComercialService politica, IConfiguracionAdminService configuracion) : Controller
{
    [HttpGet] public async Task<IActionResult> Index()
    {
        var p = await politica.ObtenerAsync();
        return View(new ConfiguracionPanelViewModel { CostoEnvio=p.CostoEnvio,UmbralGratis=p.UmbralGratis,PlazoDias=p.PlazoDias,PlazoCambios=p.PlazoCambios,
            Mensaje1=p.MensajesBarra.ElementAtOrDefault(0),Mensaje2=p.MensajesBarra.ElementAtOrDefault(1),Mensaje3=p.MensajesBarra.ElementAtOrDefault(2),
            WhatsApp=p.ContactoWhatsApp,Instagram=p.InstagramUrl,Tiktok=p.TiktokUrl,Facebook=p.FacebookUrl });
    }
    [HttpPost] public async Task<IActionResult> Index(ConfiguracionPanelViewModel model)
    {
        if (ModelState.IsValid)
        {
            try {
                await configuracion.GuardarAsync(new(model.PlazoDias,model.PlazoCambios,model.CostoEnvio,model.UmbralGratis,
                    [model.Mensaje1 ?? "",model.Mensaje2 ?? "",model.Mensaje3 ?? ""],model.WhatsApp,model.Instagram,model.Tiktok,model.Facebook));
                TempData["Exito"]="Configuración guardada. Los cambios ya se aplican en la tienda."; return RedirectToAction(nameof(Index));
            } catch (DomainException ex) { ModelState.AddModelError("",ex.Message); }
        }
        return View(model);
    }
}
