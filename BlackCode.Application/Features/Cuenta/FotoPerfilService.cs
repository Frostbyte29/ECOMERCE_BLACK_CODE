using BlackCode.Application.Abstractions;
using BlackCode.Application.Features.Administracion;
using BlackCode.Domain.Common;

namespace BlackCode.Application.Features.Cuenta;

public record FotoPerfilDto(byte[] Contenido, string TipoContenido);
public interface IFotoPerfilService
{
    Task<bool> TieneFotoAsync(CancellationToken ct = default);
    Task<FotoPerfilDto?> ObtenerAsync(CancellationToken ct = default);
    Task GuardarAsync(Stream contenido, string nombre, CancellationToken ct = default);
    Task EliminarAsync(CancellationToken ct = default);
}

/// <summary>Valida y gestiona exclusivamente la foto del cliente de la sesión actual.</summary>
public sealed class FotoPerfilService(IAlmacenFotosPerfil almacen, IUsuarioActual usuario,
    IEnumerable<IFormatoImagenProducto> formatos) : IFotoPerfilService
{
    public const int MaximoBytes = 5 * 1024 * 1024;
    private int UsuarioId => usuario.EstaAutenticado && !usuario.EsAdmin && usuario.UsuarioId is int id
        ? id : throw new DomainException("Inicia sesión como cliente para gestionar tu foto.");
    public Task<bool> TieneFotoAsync(CancellationToken ct = default) => almacen.ExisteAsync(UsuarioId, ct);
    public async Task<FotoPerfilDto?> ObtenerAsync(CancellationToken ct = default)
    {
        var bytes = await almacen.LeerAsync(UsuarioId, ct);
        if (bytes is null) return null;
        var formato = formatos.FirstOrDefault(f => f.EsValida(bytes));
        return formato is null ? null : new(bytes, formato.ExtensionAlmacenamiento == ".jpg"
            ? "image/jpeg" : "image/" + formato.ExtensionAlmacenamiento.TrimStart('.'));
    }
    public async Task GuardarAsync(Stream contenido, string nombre, CancellationToken ct = default)
    {
        var id = UsuarioId;
        var extension = Path.GetExtension(nombre).ToLowerInvariant();
        var formato = formatos.SingleOrDefault(f => f.Extensiones.Contains(extension));
        if (formato is null) throw new DomainException("Selecciona una foto JPG, PNG o WebP.");
        using var memoria = new MemoryStream();
        var bloque = new byte[81920];
        int leidos;
        while ((leidos = await contenido.ReadAsync(bloque, ct)) > 0)
        {
            if (memoria.Length + leidos > MaximoBytes) throw new DomainException("La foto no debe superar los 5 MB.");
            await memoria.WriteAsync(bloque.AsMemory(0, leidos), ct);
        }
        var bytes = memoria.ToArray();
        if (!formato.EsValida(bytes)) throw new DomainException("El archivo no es una imagen válida o está incompleto.");
        await almacen.GuardarAsync(id, bytes, ct);
    }
    public Task EliminarAsync(CancellationToken ct = default) => almacen.EliminarAsync(UsuarioId, ct);
}
