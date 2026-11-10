using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Common.Webhooks;
using Mensajeria;

namespace Servidor;

public static class WebhookPagos
{
    public const string ClaveSecreto = "WebhookPagosSecreto";

    public static void MapWebhookPagos(this WebApplication app)
    {
        app.MapPost("/api/webhooks/pagos", async (HttpRequest pedido, IConfiguration configuracion) =>
        {
            using StreamReader lector = new StreamReader(pedido.Body, Encoding.UTF8);
            string cuerpo = await lector.ReadToEndAsync();

            if (!FirmaEsValida(cuerpo, pedido.Headers[FirmaWebhook.Header], configuracion.LeerObligatoria(ClaveSecreto)))
                return Results.Unauthorized();

            NotificacionPago? notificacion;
            try
            {
                notificacion = JsonSerializer.Deserialize<NotificacionPago>(cuerpo);
            }
            catch (JsonException)
            {
                return Results.BadRequest();
            }

            if (notificacion == null)
                return Results.BadRequest();

            return Results.Ok();
        });
    }

    private static bool FirmaEsValida(string cuerpo, string? firmaRecibida, string secreto)
    {
        if (string.IsNullOrEmpty(firmaRecibida))
            return false;

        byte[] esperada = Encoding.UTF8.GetBytes(FirmaWebhook.Calcular(cuerpo, secreto));
        return CryptographicOperations.FixedTimeEquals(esperada, Encoding.UTF8.GetBytes(firmaRecibida));
    }
}
