namespace BlackCode.Application.Features.Administracion;

public interface IEdicionProductoService
{
    Task GuardarAsync(ProductoEdicionDto producto, ArchivoImagenDto? archivo);
    Task GuardarGaleriaAsync(ProductoEdicionDto producto, IReadOnlyList<ArchivoImagenDto> archivos);
}

// SRP: coordina el guardado del producto y compensa una carga si los datos son rechazados.
public sealed class EdicionProductoService(IAdministracionService productos, IImagenProductoService imagenes) : IEdicionProductoService
{
    public async Task GuardarGaleriaAsync(ProductoEdicionDto producto, IReadOnlyList<ArchivoImagenDto> archivos)
    {
        var conservadas = producto.Imagenes?.ToList() ?? [];
        if (conservadas.Count + archivos.Count is < 1 or > 6)
            throw new BlackCode.Domain.Common.DomainException("El producto debe tener entre 1 y 6 imágenes.");
        var cargadas = new List<string>();
        try
        {
            foreach (var archivo in archivos) cargadas.Add(await imagenes.GuardarAsync(archivo));
            var galeria = conservadas.Concat(cargadas).ToList();
            await productos.GuardarAsync(producto with { Imagen = galeria[0], Imagenes = galeria });
        }
        catch
        {
            foreach (var url in cargadas) await imagenes.EliminarAsync(url);
            throw;
        }
    }
    public async Task GuardarAsync(ProductoEdicionDto producto, ArchivoImagenDto? archivo)
    {
        string? nuevaImagen = null;
        try
        {
            if (archivo is not null)
            {
                nuevaImagen = await imagenes.GuardarAsync(archivo);
                producto = producto with { Imagen = nuevaImagen,
                    Imagenes = producto.Imagenes is null ? null : new[] { nuevaImagen }.Concat(producto.Imagenes.Skip(1)).ToList() };
            }
            await productos.GuardarAsync(producto);
        }
        catch
        {
            if (nuevaImagen is not null) await imagenes.EliminarAsync(nuevaImagen);
            throw;
        }
    }
}
