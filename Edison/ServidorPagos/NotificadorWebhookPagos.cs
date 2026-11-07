using System.Text;
using System.Text.Json;
using Common.Webhooks;
using Mensajeria;
using ServidorPagos.Modelos;

namespace ServidorPagos;

public class NotificadorWebhookPagos(IConfiguration configuracion)
{
    public const string ClaveHabilitado = "WebhookPagosHabilitado";
    public const string ClaveUrl = "WebhookPagosUrl";
    public const string ClaveSecreto = "WebhookPagosSecreto";
    public const string ClaveReintentos = "WebhookPagosReintentos";

    private static readonly HttpClient httpClient = new HttpClient();

    public async Task NotificarAsync(Pago pago)
    {
        if (!bool.Parse(configuracion.LeerObligatoria(ClaveHabilitado)))
            return;

        string json = JsonSerializer.Serialize(new NotificacionPago(pago.Id, pago.IdReserva, pago.Monto, pago.Fecha));
        string firma = FirmaWebhook.Calcular(json, configuracion.LeerObligatoria(ClaveSecreto));
        int reintentos = int.Parse(configuracion.LeerObligatoria(ClaveReintentos));

        for (int intento = 1; intento <= reintentos; intento++)
        {
            try
            {
                using StringContent contenido = new StringContent(json, Encoding.UTF8, "application/json");
                contenido.Headers.Add(FirmaWebhook.Header, firma);
                using HttpResponseMessage respuesta =
                    await httpClient.PostAsync(configuracion.LeerObligatoria(ClaveUrl), contenido);
                if (respuesta.IsSuccessStatusCode)
                    return;

                Console.WriteLine($"El webhook respondió {(int)respuesta.StatusCode} para el pago #{pago.Id} (intento {intento})");
            }
            catch (Exception e)
            {
                Console.WriteLine($"No se pudo notificar el pago #{pago.Id} (intento {intento}): {e.Message}");
            }

            await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, intento)));
        }

        Console.WriteLine($"Se agotaron los reintentos del webhook para el pago #{pago.Id}");
    }
}
