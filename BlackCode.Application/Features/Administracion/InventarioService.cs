using BlackCode.Application.Abstractions;
using BlackCode.Domain.Catalogo;
using BlackCode.Domain.Common;
namespace BlackCode.Application.Features.Administracion;
public interface IInventarioService
{
    void Actualizar(Producto producto, IReadOnlyList<VarianteEdicionDto> variantes, bool nuevo);
}
public sealed class InventarioService(IUsuarioActual usuario) : IInventarioService
{
    public void Actualizar(Producto producto, IReadOnlyList<VarianteEdicionDto> variantes, bool nuevo)
    {
        if (!usuario.EsAdmin) throw new DomainException("Acceso restringido.");
        if (variantes.Count == 0 || variantes.Any(v => string.IsNullOrWhiteSpace(v.Talla)
            || v.Talla.Length > 20 || v.Stock < 0 || v.Stock > 100000)
            || variantes.Select(v => v.Talla.Trim().ToLowerInvariant()).Distinct().Count() != variantes.Count)
            throw new DomainException("Usa tallas únicas y existencias entre 0 y 100000.");
        if (variantes.Count > 30 || (nuevo && variantes.Any(v => v.Id != 0)) || (!nuevo && (
            producto.Variantes.Any(actual => variantes.All(v => v.Id != actual.Id)) ||
            variantes.Where(v => v.Id != 0).Select(v => v.Id).Distinct().Count() != variantes.Count(v => v.Id != 0) ||
            variantes.Any(v => v.Id != 0 && producto.Variantes.All(actual => actual.Id != v.Id)))))
            throw new DomainException("Las variantes cambiaron. Recarga la página.");
        foreach (var entrada in variantes)
        {
            var variante = entrada.Id == 0 ? new VarianteProducto { Sku = Guid.NewGuid().ToString("N") }
                : producto.Variantes.Single(v => v.Id == entrada.Id);
            variante.Talla = entrada.Talla.Trim();
            variante.Stock = entrada.Stock;
            variante.Activo = entrada.Activo;
            if (entrada.Id == 0) producto.Variantes.Add(variante);
        }
    }
}
