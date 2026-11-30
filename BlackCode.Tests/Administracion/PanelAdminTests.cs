using BlackCode.Application.Abstractions;
using BlackCode.Application.Features.Administracion;
using BlackCode.Application.Features.Configuracion;
using BlackCode.Domain.Catalogo;
using BlackCode.Domain.Common;
using BlackCode.Domain.Pedidos;
using BlackCode.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BlackCode.Tests.Administracion;

public sealed class PanelAdminTests
{
    private static AppDbContext Db() => new(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private sealed class Usuario(bool admin = true) : IUsuarioActual { public int? UsuarioId => 1; public bool EstaAutenticado => true; public bool EsAdmin => admin; }

    [Fact]
    public async Task Reporte_incluye_limites_de_Lima_y_excluye_pago_pendiente_y_cancelacion()
    {
        await using var db = Db();
        var inicio = new DateTime(2026,11,1,5,0,0,DateTimeKind.Utc);
        db.Pedidos.AddRange(
            Pedido(inicio.AddTicks(-1),EstadoPedido.Pagado,EstadoPago.Aprobado),
            Pedido(inicio,EstadoPedido.Pagado,EstadoPago.Aprobado),
            Pedido(inicio.AddDays(1).AddTicks(-1),EstadoPedido.Entregado,EstadoPago.Aprobado),
            Pedido(inicio.AddDays(1),EstadoPedido.Pagado,EstadoPago.Aprobado),
            Pedido(inicio,EstadoPedido.PendientePago,EstadoPago.Pendiente),
            Pedido(inicio,EstadoPedido.Cancelado,EstadoPago.Aprobado));
        await db.SaveChangesAsync();
        var service = new ResumenAdminService(db,new Usuario(),TimeProvider.System);
        var ventas = await service.VentasAsync(new(2026,11,1),new(2026,11,1));
        Assert.Equal(2,ventas.Count); Assert.Equal(100,ventas.Sum(v=>v.Total));
        await Assert.ThrowsAsync<DomainException>(() => service.VentasAsync(new(2026,11,2),new(2026,11,1)));
        await Assert.ThrowsAsync<DomainException>(() => new ResumenAdminService(db,new Usuario(false),TimeProvider.System).ObtenerAsync());
    }

    [Fact]
    public async Task Configuracion_guardada_se_lee_en_tienda_y_rechaza_URL_activa()
    {
        await using var db = Db();
        var service = new ConfiguracionAdminService(db,new Usuario());
        var dto = new PoliticaComercialDto("3 días","7 días",20,250,["Envío gratis desde S/ 250","",""],"51999999999",null,null,null);
        await service.GuardarAsync(dto);
        var politica = await new PoliticaComercialService(db).ObtenerAsync();
        Assert.Equal(20,politica.CostoEnvio); Assert.Equal(250,politica.UmbralGratis); Assert.Single(politica.MensajesBarra);
        await Assert.ThrowsAsync<DomainException>(()=>service.GuardarAsync(dto with { InstagramUrl="javascript:alert(1)" }));
        await Assert.ThrowsAsync<DomainException>(()=>new ConfiguracionAdminService(db,new Usuario(false)).GuardarAsync(dto));
    }

    [Fact]
    public async Task Catalogos_protegen_referencias_y_validan_duplicados()
    {
        await using var db = Db();
        var service = new CatalogosAdminService([new EditorCategorias(db),new EditorMateriales(db),new EditorColores(db)],new Usuario());
        await service.GuardarAsync("categorias",new(0,"Anillos",Slug:"anillos"));
        var c = Assert.Single(await service.ListarAsync("categorias"));
        db.Productos.Add(new Producto { CategoriaId=c.Id }); await db.SaveChangesAsync();
        await Assert.ThrowsAsync<DomainException>(()=>service.EliminarAsync("categorias",c.Id));
        await Assert.ThrowsAsync<DomainException>(()=>service.GuardarAsync("categorias",new(0," anillos ",Slug:"otro")));
        await service.GuardarAsync("materiales",new(0,"Titanio","Material de prueba"));
        var m=Assert.Single(await service.ListarAsync("materiales"));
        await service.EliminarAsync("materiales",m.Id); Assert.Empty(await service.ListarAsync("materiales"));
        await Assert.ThrowsAsync<DomainException>(()=>service.GuardarAsync("colores",new(0,"Negro","red")));
        await service.GuardarAsync("colores",new(0,"Negro","#000000"));
        Assert.Single(await service.ListarAsync("colores"));
    }

    [Fact]
    public void Agregar_talla_conserva_identidad_y_no_permite_borrar_variantes_historicas()
    {
        var p = new Producto { Variantes=[new VarianteProducto { Id=5,Talla="7",Sku="EXISTENTE",Stock=8 }] };
        var service = new InventarioService(new Usuario());
        service.Actualizar(p,[new(5,"7",8,true),new(0,"8",2,true)],false);
        Assert.Equal(2,p.Variantes.Count); Assert.Equal("EXISTENTE",p.Variantes[0].Sku);
        Assert.Throws<DomainException>(()=>service.Actualizar(p,[new(0,"9",1,true)],false));
    }
    private static Pedido Pedido(DateTime fecha,EstadoPedido estado,EstadoPago pago) => new() {
        Codigo=Guid.NewGuid().ToString("N"),EnvioNombreCompleto="Cliente prueba",CreadoUtc=fecha,Estado=estado,Total=50,
        Pago=new Pago { Estado=pago,Monto=50,Referencia="PRUEBA" }
    };
}
