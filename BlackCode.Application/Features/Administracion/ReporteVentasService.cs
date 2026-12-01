using System.Globalization;
using System.Text;
namespace BlackCode.Application.Features.Administracion;

public interface IReporteVentasService { Task<ArchivoReporteDto> ExportarAsync(DateOnly desde, DateOnly hasta); }
// SRP: exporta el mismo conjunto de ventas confirmadas que muestra el reporte.
public sealed class ReporteVentasService(IResumenAdminService resumen) : IReporteVentasService
{
    public async Task<ArchivoReporteDto> ExportarAsync(DateOnly desde, DateOnly hasta)
    {
        var lineas = new List<string> { "Pedido,Cliente,Fecha Lima,Estado,Total PEN" };
        foreach (var v in await resumen.VentasAsync(desde,hasta))
            lineas.Add(string.Join(",", Celda(v.Codigo),Celda(v.Cliente),Celda(v.Fecha.AddHours(-5).ToString("yyyy-MM-dd HH:mm")),Celda(v.Estado.ToString()),v.Total.ToString("F2",CultureInfo.InvariantCulture)));
        var texto = "\uFEFF" + string.Join("\r\n",lineas);
        return new(Encoding.UTF8.GetBytes(texto),"text/csv; charset=utf-8",$"ventas-{desde:yyyyMMdd}-{hasta:yyyyMMdd}.csv");
    }
    private static string Celda(string valor)
    {
        // Evita que Excel interprete datos del cliente como fórmulas.
        if (valor.TrimStart().Length > 0 && "=+-@".Contains(valor.TrimStart()[0])) valor = "'" + valor;
        return "\"" + valor.Replace("\"","\"\"") + "\"";
    }
}
