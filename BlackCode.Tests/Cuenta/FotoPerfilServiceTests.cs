using BlackCode.Application.Abstractions;
using BlackCode.Application.Features.Administracion;
using BlackCode.Application.Features.Cuenta;
using BlackCode.Domain.Common;

namespace BlackCode.Tests.Cuenta;

public sealed class FotoPerfilServiceTests
{
    private static byte[] Png() => Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+a1eYAAAAASUVORK5CYII=");
    private sealed class Sesion(int? id, bool admin = false) : IUsuarioActual
    {
        public int? UsuarioId => id;
        public bool EstaAutenticado => id.HasValue;
        public bool EsAdmin => admin;
    }
    private sealed class Almacen : IAlmacenFotosPerfil
    {
        private readonly Dictionary<int, byte[]> fotos = [];
        public Task<bool> ExisteAsync(int id, CancellationToken ct = default) => Task.FromResult(fotos.ContainsKey(id));
        public Task<byte[]?> LeerAsync(int id, CancellationToken ct = default) => Task.FromResult(fotos.GetValueOrDefault(id));
        public Task GuardarAsync(int id, byte[] bytes, CancellationToken ct = default) { fotos[id] = bytes; return Task.CompletedTask; }
        public Task EliminarAsync(int id, CancellationToken ct = default) { fotos.Remove(id); return Task.CompletedTask; }
    }
    private static FotoPerfilService Servicio(Almacen almacen, int? id = 1, bool admin = false)
        => new(almacen, new Sesion(id, admin), [new FormatoImagenJpeg(), new FormatoImagenPng(), new FormatoImagenWebp()]);

    [Fact]
    public async Task Foto_pertenece_solo_al_cliente_y_puede_quitarse()
    {
        var almacen = new Almacen();
        var uno = Servicio(almacen);
        using var archivo = new MemoryStream(Png());
        await uno.GuardarAsync(archivo, "../../perfil.PNG");
        Assert.True(await uno.TieneFotoAsync());
        var foto = await uno.ObtenerAsync();
        Assert.NotNull(foto); Assert.Equal("image/png", foto.TipoContenido); Assert.Equal(Png(), foto.Contenido);
        Assert.Null(await Servicio(almacen, 2).ObtenerAsync());
        await Servicio(almacen, 2).EliminarAsync();
        Assert.True(await uno.TieneFotoAsync());
        await uno.EliminarAsync();
        Assert.False(await uno.TieneFotoAsync());
    }

    [Theory]
    [InlineData("foto.jpg")]
    [InlineData("foto.svg")]
    [InlineData("foto.exe")]
    public async Task Rechaza_tipo_falso_sin_reemplazar_foto_anterior(string nombre)
    {
        var svc = Servicio(new Almacen());
        using var correcta = new MemoryStream(Png());
        await svc.GuardarAsync(correcta, "foto.png");
        using var falsa = new MemoryStream(Png());
        await Assert.ThrowsAsync<DomainException>(() => svc.GuardarAsync(falsa, nombre));
        Assert.Equal(Png(), (await svc.ObtenerAsync())!.Contenido);
    }

    [Fact]
    public async Task Rechaza_truncados_y_archivos_mayores_a_cinco_megas()
    {
        var svc = Servicio(new Almacen());
        using var truncado = new MemoryStream(Png()[..20]);
        await Assert.ThrowsAsync<DomainException>(() => svc.GuardarAsync(truncado, "foto.png"));
        using var enorme = new MemoryStream(new byte[FotoPerfilService.MaximoBytes + 1]);
        await Assert.ThrowsAsync<DomainException>(() => svc.GuardarAsync(enorme, "foto.png"));
        Assert.False(await svc.TieneFotoAsync());
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData(1, true)]
    public async Task Rechaza_invitados_y_administradores(int? id, bool admin)
    {
        var svc = Servicio(new Almacen(), id, admin);
        using var archivo = new MemoryStream(Png());
        await Assert.ThrowsAsync<DomainException>(() => svc.GuardarAsync(archivo, "foto.png"));
        await Assert.ThrowsAsync<DomainException>(() => svc.ObtenerAsync());
    }
}
