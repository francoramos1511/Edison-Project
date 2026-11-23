using Mensajeria;
using System.Net.Http.Json;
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
        Console.WriteLine($"[comprobantes] Comprobante de la venta #{comprobante.IdPago} generado");

        string? webhookUrl = configuracion[ClaveWebhookUrl];
        if (!string.IsNullOrWhiteSpace(webhookUrl))
            await NotificarWebhookAsync(webhookUrl, comprobante);
    }

    private static readonly HttpClient httpClient = new HttpClient();

    // Fallo de red o el endpoint caido no deben perder el comprobante: ya se escribio a disco antes
    // de llegar aca, asi que solo logueamos y seguimos (no relanzamos, para no reencolar el evento).
    private static async Task NotificarWebhookAsync(string webhookUrl, ComprobanteVenta comprobante)
    {
        try
        {
            var payload = new
            {
                idPago = comprobante.IdPago,
                idReserva = comprobante.IdReserva,
                modelo = comprobante.Modelo,
                importe = comprobante.Importe,
                fecha = comprobante.Fecha
            };

            HttpResponseMessage respuesta = await httpClient.PostAsJsonAsync(webhookUrl, payload);
            if (!respuesta.IsSuccessStatusCode)
                Console.WriteLine($"El webhook respondio {(int)respuesta.StatusCode} para la venta #{comprobante.IdPago}");
        }
        catch (Exception e)
        {
            Console.WriteLine($"No se pudo notificar el webhook para la venta #{comprobante.IdPago}: {e.Message}");
        }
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
