using Mensajeria;
using Microsoft.Extensions.Configuration;
using ServidorComprobantes.Modelos;

namespace ServidorComprobantes;

public class GeneradorDeComprobantes(IConfiguration configuracion)
{
    public const string ClaveCarpeta = "CarpetaComprobantesVenta";
    public const string ClaveTiempoDeGeneracion = "TiempoDeGeneracionComprobante";
    public const string ClaveWebhookUrl = "WebhookComprobantesUrl";

    public async Task GenerarAsync(ComprobanteVenta comprobante)
    {
        // Generar un comprobante real podria demorar (PDF, firma, etc.); lo simulamos para que
        // SC2 (escalar con --scale) tenga un efecto visible y medible al probarlo.
        int segundosDeGeneracion = int.Parse(configuracion.LeerObligatoria(ClaveTiempoDeGeneracion));
        await Task.Delay(TimeSpan.FromSeconds(segundosDeGeneracion));

        string carpeta = configuracion.LeerObligatoria(ClaveCarpeta);
        Directory.CreateDirectory(carpeta);

        string texto = GenerarTexto(comprobante);
        string ruta = Path.Combine(carpeta, $"Comprobante_Venta_{comprobante.IdPago}.txt");
        await File.WriteAllTextAsync(ruta, texto);

        // SC3 (opcional): si hay una URL de webhook configurada, se notifica al terminar.
        string? webhookUrl = configuracion[ClaveWebhookUrl];
        if (!string.IsNullOrWhiteSpace(webhookUrl))
            await NotificarWebhookAsync(webhookUrl, comprobante);
    }

    private static Task NotificarWebhookAsync(string webhookUrl, ComprobanteVenta comprobante)
    {
        // TODO: implementar el envio real (proximo commit)
        return Task.CompletedTask;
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
