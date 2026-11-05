using Mensajeria;
using Microsoft.Extensions.Configuration;
using ServidorComprobantes.Modelos;

namespace ServidorComprobantes;

public class GeneradorDeComprobantes(IConfiguration configuracion)
{
    public const string ClaveCarpeta = "CarpetaComprobantesVenta";

    public async Task GenerarAsync(ComprobanteVenta comprobante)
    {
        string carpeta = configuracion.LeerObligatoria(ClaveCarpeta);
        Directory.CreateDirectory(carpeta);

        string texto = GenerarTexto(comprobante);
        string ruta = Path.Combine(carpeta, $"Comprobante_Venta_{comprobante.IdPago}.txt");
        await File.WriteAllTextAsync(ruta, texto);
    }

    public static string GenerarTexto(ComprobanteVenta comprobante)
    {
        return
            "COMPROBANTE DE VENTA\n" +
            $"Venta #{comprobante.IdPago}\n" +
            $"Reserva asociada: #{comprobante.IdReserva}\n" +
            $"Comprador: {comprobante.Usuario}\n" +
            $"Vehículo: {comprobante.Modelo}\n" +
            $"Importe: {comprobante.Importe:F2}\n" +
            $"Fecha de venta: {comprobante.Fecha:yyyy-MM-dd HH:mm:ss}";
    }
}
