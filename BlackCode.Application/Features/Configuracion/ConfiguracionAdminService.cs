using System.Globalization;
using BlackCode.Application.Abstractions;
using BlackCode.Domain.Common;
using BlackCode.Domain.Configuracion;
using Microsoft.EntityFrameworkCore;

namespace BlackCode.Application.Features.Configuracion;

public interface IConfiguracionAdminService
{
    Task GuardarAsync(PoliticaComercialDto politica);
}

// SRP: valida y guarda únicamente la configuración comercial editable, nunca credenciales.
public sealed class ConfiguracionAdminService(IAppDbContext db, IUsuarioActual usuario) : IConfiguracionAdminService
{
    public async Task GuardarAsync(PoliticaComercialDto p)
    {
        if (!usuario.EsAdmin) throw new DomainException("Acceso restringido.");
        if (p.CostoEnvio < 0 || p.CostoEnvio > 10000 || p.UmbralGratis < 0 || p.UmbralGratis > 999999 ||
            string.IsNullOrWhiteSpace(p.PlazoDias) || p.PlazoDias.Length > 120 || string.IsNullOrWhiteSpace(p.PlazoCambios) || p.PlazoCambios.Length > 120 ||
            p.MensajesBarra.Count > 3 || p.MensajesBarra.Any(m => m.Length > 160))
            throw new DomainException("Revisa los importes, plazos y mensajes (máximo 160 caracteres).");
        if (!string.IsNullOrWhiteSpace(p.ContactoWhatsApp) && !System.Text.RegularExpressions.Regex.IsMatch(p.ContactoWhatsApp, @"\A[0-9]{9,15}\z"))
            throw new DomainException("WhatsApp debe contener entre 9 y 15 dígitos, incluido el código de país.");
        foreach (var url in new[] { p.InstagramUrl, p.TiktokUrl, p.FacebookUrl })
            if (!string.IsNullOrWhiteSpace(url) && (url.Length > 300 || !Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != "https"))
                throw new DomainException("Las redes sociales deben tener una dirección HTTPS válida.");
        var valores = new Dictionary<string, string> {
            ["Shipping:FlatCost"] = p.CostoEnvio.ToString(CultureInfo.InvariantCulture),
            ["Shipping:FreeThreshold"] = p.UmbralGratis.ToString(CultureInfo.InvariantCulture),
            ["Policy:ShippingDays"] = p.PlazoDias.Trim(), ["Policy:ReturnDays"] = p.PlazoCambios.Trim(),
            ["Contact:WhatsApp"] = p.ContactoWhatsApp?.Trim() ?? "",
            ["Social:Instagram"] = p.InstagramUrl?.Trim() ?? "", ["Social:Tiktok"] = p.TiktokUrl?.Trim() ?? "",
            ["Social:Facebook"] = p.FacebookUrl?.Trim() ?? ""
        };
        for (var i = 0; i < 3; i++) valores[$"Banner:Message{i+1}"] = p.MensajesBarra.ElementAtOrDefault(i)?.Trim() ?? "";
        var actuales = await db.ConfiguracionesTienda.Where(c => valores.Keys.Contains(c.Clave)).ToDictionaryAsync(c => c.Clave);
        foreach (var (clave, valor) in valores)
            if (actuales.TryGetValue(clave, out var actual)) actual.Valor = valor;
            else db.ConfiguracionesTienda.Add(new ConfiguracionTienda { Clave = clave, Valor = valor });
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException) { throw new DomainException("La configuración cambió en otra ventana. Recarga e inténtalo nuevamente."); }
    }
}
