using BlackCode.Application.Abstractions;
using BlackCode.Application.Features.Cuenta;
using BlackCode.Domain.Common;
using BlackCode.Domain.Compras;
using BlackCode.Domain.Pedidos;
using BlackCode.Domain.Usuarios;
using BlackCode.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BlackCode.Tests.Cuenta;

public sealed class ResumenCuentaServiceTests
{
    private static AppDbContext Db() => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private sealed class Sesion(int? id = 1, bool admin = false) : IUsuarioActual
    {
        public int? UsuarioId => id;
        public bool EstaAutenticado => id.HasValue;
        public bool EsAdmin => admin;
    }

    [Fact]
    public async Task Resumen_solo_cuenta_datos_propios_y_limita_los_pedidos_recientes()
    {
        await using var db = Db();
        db.Usuarios.Add(new Usuario { Id = 1, NombreCompleto = "Cliente Uno", Correo = "uno@example.test" });
        for (var i = 1; i <= 5; i++)
            db.Pedidos.Add(new Pedido { Id = i, UsuarioId = 1, Codigo = $"BC-{i}",
                CreadoUtc = new DateTime(2026, 11, i), Total = 50 + i,
                Items = [new ItemPedido { NombreProductoCopia = "Nombre al comprar", Cantidad = 2 }] });
        db.Pedidos.Add(new Pedido { Id = 6, UsuarioId = 2, Codigo = "AJENO", CreadoUtc = new DateTime(2026, 12, 1) });
        db.Favoritos.AddRange(new Favorito { UsuarioId = 1, ProductoId = 10 }, new Favorito { UsuarioId = 2, ProductoId = 11 });
        db.DireccionesGuardadas.AddRange(new DireccionGuardada { UsuarioId = 1 }, new DireccionGuardada { UsuarioId = 2 });
        await db.SaveChangesAsync();

        var dto = await new ResumenCuentaService(db, new Sesion()).ObtenerAsync();
        Assert.NotNull(dto);
        Assert.Equal("uno@example.test", dto.Correo);
        Assert.Equal(5, dto.Pedidos);
        Assert.Equal(1, dto.Favoritos);
        Assert.Equal(1, dto.Direcciones);
        Assert.Equal(new[] { "BC-5", "BC-4", "BC-3" }, dto.Recientes.Select(p => p.Codigo));
        Assert.All(dto.Recientes, p => { Assert.Equal("Nombre al comprar", p.Producto); Assert.Equal(2, p.Unidades); });
        Assert.Equal(55, dto.Recientes[0].Total);
    }

    [Fact]
    public async Task Cliente_nuevo_recibe_contadores_en_cero()
    {
        await using var db = Db();
        db.Usuarios.Add(new Usuario { Id = 1 });
        await db.SaveChangesAsync();
        var dto = await new ResumenCuentaService(db, new Sesion()).ObtenerAsync();
        Assert.NotNull(dto);
        Assert.Equal(0, dto.Pedidos + dto.Favoritos + dto.Direcciones);
        Assert.Empty(dto.Recientes);
    }

    [Fact]
    public async Task Rechaza_consulta_sin_sesion_o_desde_administrador()
    {
        await using var db = Db();
        await Assert.ThrowsAsync<DomainException>(() => new ResumenCuentaService(db, new Sesion(null)).ObtenerAsync());
        await Assert.ThrowsAsync<DomainException>(() => new ResumenCuentaService(db, new Sesion(1, true)).ObtenerAsync());
    }

    [Fact]
    public async Task No_devuelve_datos_de_usuario_inactivo()
    {
        await using var db = Db();
        db.Usuarios.Add(new Usuario { Id = 1, Activo = false });
        await db.SaveChangesAsync();
        Assert.Null(await new ResumenCuentaService(db, new Sesion()).ObtenerAsync());
    }
}
