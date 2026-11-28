using BlackCode.Application.Abstractions;
using BlackCode.Domain.Catalogo;
using BlackCode.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace BlackCode.Application.Features.Administracion;

public record CatalogoAdminDto(int Id, string Nombre, string? Detalle = null, string? Slug = null, bool Activo = true);
public interface IEditorCatalogo
{
    string Tipo { get; }
    Task<IReadOnlyList<CatalogoAdminDto>> ListarAsync();
    Task GuardarAsync(CatalogoAdminDto item);
    Task EliminarAsync(int id);
}
public interface ICatalogosAdminService
{
    Task<IReadOnlyList<CatalogoAdminDto>> ListarAsync(string tipo);
    Task GuardarAsync(string tipo, CatalogoAdminDto item);
    Task EliminarAsync(string tipo, int id);
}

// DIP/OCP: resuelve editores registrados; cada catálogo conserva sus reglas particulares.
public sealed class CatalogosAdminService(IEnumerable<IEditorCatalogo> editores, IUsuarioActual usuario) : ICatalogosAdminService
{
    private IEditorCatalogo Resolver(string tipo)
    {
        if (!usuario.EsAdmin) throw new DomainException("Acceso restringido.");
        return editores.SingleOrDefault(e => e.Tipo == tipo) ?? throw new DomainException("Catálogo no válido.");
    }
    public Task<IReadOnlyList<CatalogoAdminDto>> ListarAsync(string tipo) => Resolver(tipo).ListarAsync();
    public Task EliminarAsync(string tipo, int id) => Resolver(tipo).EliminarAsync(id);
    public async Task GuardarAsync(string tipo, CatalogoAdminDto item)
    {
        var editor = Resolver(tipo);
        if (string.IsNullOrWhiteSpace(item.Nombre) || item.Nombre.Trim().Length > 60 || item.Detalle?.Length > 250)
            throw new DomainException("Escribe un nombre de hasta 60 caracteres y un detalle de hasta 250.");
        if ((await editor.ListarAsync()).Any(i => i.Id != item.Id && string.Equals(i.Nombre, item.Nombre.Trim(), StringComparison.OrdinalIgnoreCase)))
            throw new DomainException("Ya existe un registro con ese nombre.");
        try { await editor.GuardarAsync(item with { Nombre = item.Nombre.Trim() }); }
        catch (DbUpdateException) { throw new DomainException("No se pudo guardar: el registro cambió o su nombre ya existe. Recarga la lista."); }
    }
}

// SRP: edición de categorías y protección de sus productos asociados.
public sealed class EditorCategorias(IAppDbContext db) : IEditorCatalogo
{
    public string Tipo => "categorias";
    public async Task<IReadOnlyList<CatalogoAdminDto>> ListarAsync() => await db.Categorias.AsNoTracking().OrderBy(c => c.Nombre)
        .Select(c => new CatalogoAdminDto(c.Id,c.Nombre,c.Descripcion,c.Slug,c.Activo)).ToListAsync();
    public async Task GuardarAsync(CatalogoAdminDto item)
    {
        if (string.IsNullOrWhiteSpace(item.Slug) || item.Slug.Length > 80 || !System.Text.RegularExpressions.Regex.IsMatch(item.Slug,@"\A[a-z0-9]+(?:-[a-z0-9]+)*\z"))
            throw new DomainException("Usa un identificador de hasta 80 caracteres: minúsculas, números y guiones.");
        if (await db.Categorias.AnyAsync(c => c.Slug == item.Slug && c.Id != item.Id)) throw new DomainException("El identificador ya existe.");
        var entity = item.Id == 0 ? new Categoria() : await db.Categorias.FindAsync(item.Id) ?? throw new DomainException("Categoría no encontrada.");
        entity.Nombre = item.Nombre; entity.Descripcion = item.Detalle; entity.Slug = item.Slug; entity.Activo = item.Activo;
        if (item.Id == 0) db.Categorias.Add(entity);
        await db.SaveChangesAsync();
    }
    public async Task EliminarAsync(int id)
    {
        if (await db.Productos.AnyAsync(p => p.CategoriaId == id)) throw new DomainException("Esta categoría tiene productos. Puedes desactivarla desde Editar.");
        var entity = await db.Categorias.FindAsync(id) ?? throw new DomainException("La categoría ya no existe.");
        db.Categorias.Remove(entity);
        try { await db.SaveChangesAsync(); } catch (DbUpdateException) { throw new DomainException("La categoría está en uso. Recarga la lista."); }
    }
}

// SRP: edición de materiales, conservando las referencias del catálogo.
public sealed class EditorMateriales(IAppDbContext db) : IEditorCatalogo
{
    public string Tipo => "materiales";
    public async Task<IReadOnlyList<CatalogoAdminDto>> ListarAsync() => await db.Materiales.AsNoTracking().OrderBy(c => c.Nombre)
        .Select(c => new CatalogoAdminDto(c.Id,c.Nombre,c.Descripcion,null,true)).ToListAsync();
    public async Task GuardarAsync(CatalogoAdminDto item)
    {
        var entity = item.Id == 0 ? new Material() : await db.Materiales.FindAsync(item.Id) ?? throw new DomainException("Material no encontrado.");
        entity.Nombre = item.Nombre; entity.Descripcion = item.Detalle;
        if (item.Id == 0) db.Materiales.Add(entity);
        await db.SaveChangesAsync();
    }
    public async Task EliminarAsync(int id)
    {
        if (await db.Productos.AnyAsync(p => p.MaterialId == id)) throw new DomainException("El material tiene productos asociados y debe conservarse.");
        var entity = await db.Materiales.FindAsync(id) ?? throw new DomainException("El material ya no existe.");
        db.Materiales.Remove(entity);
        try { await db.SaveChangesAsync(); } catch (DbUpdateException) { throw new DomainException("El material está en uso. Recarga la lista."); }
    }
}

// SRP: edición del nombre y código hexadecimal de colores.
public sealed class EditorColores(IAppDbContext db) : IEditorCatalogo
{
    public string Tipo => "colores";
    public async Task<IReadOnlyList<CatalogoAdminDto>> ListarAsync() => await db.Colores.AsNoTracking().OrderBy(c => c.Nombre)
        .Select(c => new CatalogoAdminDto(c.Id,c.Nombre,c.CodigoHex,null,true)).ToListAsync();
    public async Task GuardarAsync(CatalogoAdminDto item)
    {
        if (item.Detalle is null || !System.Text.RegularExpressions.Regex.IsMatch(item.Detalle,@"\A#[0-9a-fA-F]{6}\z")) throw new DomainException("Selecciona un color hexadecimal válido.");
        if (item.Nombre.Length > 40) throw new DomainException("El nombre del color admite hasta 40 caracteres.");
        var entity = item.Id == 0 ? new Color() : await db.Colores.FindAsync(item.Id) ?? throw new DomainException("Color no encontrado.");
        entity.Nombre = item.Nombre; entity.CodigoHex = item.Detalle;
        if (item.Id == 0) db.Colores.Add(entity);
        await db.SaveChangesAsync();
    }
    public async Task EliminarAsync(int id)
    {
        if (await db.Productos.AnyAsync(p => p.ColorId == id)) throw new DomainException("El color tiene productos asociados y debe conservarse.");
        var entity = await db.Colores.FindAsync(id) ?? throw new DomainException("El color ya no existe.");
        db.Colores.Remove(entity);
        try { await db.SaveChangesAsync(); } catch (DbUpdateException) { throw new DomainException("El color está en uso. Recarga la lista."); }
    }
}
