using BlackCode.Application.Abstractions;
using BlackCode.Application.Features.Cuenta;
using Microsoft.AspNetCore.Hosting;

namespace BlackCode.Infrastructure.Storage;

/// <summary>Persiste fotos privadas por usuario fuera de wwwroot, con reemplazo atómico.</summary>
public sealed class AlmacenFotosPerfil(IWebHostEnvironment entorno) : IAlmacenFotosPerfil
{
    private string Ruta(int usuarioId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(usuarioId);
        return Path.Combine(entorno.ContentRootPath, "App_Data", "perfiles", usuarioId + ".foto");
    }
    public Task<bool> ExisteAsync(int usuarioId, CancellationToken ct = default)
        => Task.FromResult(File.Exists(Ruta(usuarioId)));
    public async Task<byte[]?> LeerAsync(int usuarioId, CancellationToken ct = default)
    {
        try
        {
            await using var archivo = new FileStream(Ruta(usuarioId), FileMode.Open, FileAccess.Read,
                FileShare.Read | FileShare.Delete, 81920, true);
            if (archivo.Length > FotoPerfilService.MaximoBytes) return null;
            using var memoria = new MemoryStream();
            await archivo.CopyToAsync(memoria, ct);
            return memoria.ToArray();
        }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }
    public async Task GuardarAsync(int usuarioId, byte[] contenido, CancellationToken ct = default)
    {
        var ruta = Ruta(usuarioId);
        Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
        var temporal = ruta + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await File.WriteAllBytesAsync(temporal, contenido, ct);
            File.Move(temporal, ruta, overwrite: true);
        }
        finally { if (File.Exists(temporal)) File.Delete(temporal); }
    }
    public Task EliminarAsync(int usuarioId, CancellationToken ct = default)
    {
        var ruta = Ruta(usuarioId);
        if (File.Exists(ruta)) File.Delete(ruta);
        return Task.CompletedTask;
    }
}
