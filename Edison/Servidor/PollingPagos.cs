using System.Text.Json;
using Dominio.Excepciones;
using Dominio.Servicios;
using Mensajeria;

namespace Servidor;

public class PollingPagos(IConfiguration configuracion, LogicaReserva logicaReserva) : BackgroundService
{
    public const string ClaveWebhookHabilitado = "WebhookPagosHabilitado";
    public const string ClaveIntervalo = "IntervaloPollingPagos";

    private static readonly HttpClient httpClient = new HttpClient();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (bool.Parse(configuracion.LeerObligatoria(ClaveWebhookHabilitado)))
            return;

        TimeSpan intervalo = TimeSpan.FromSeconds(int.Parse(configuracion.LeerObligatoria(ClaveIntervalo)));
        string url = $"{configuracion.LeerObligatoria(ApiWeb.ClavePagosUrl)}/api/pagos";
        Console.WriteLine($"Webhook de pagos desactivado: se consultará Pagos cada {intervalo.TotalSeconds} segundos");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ConsultarPagosAsync(url, stoppingToken);
            }
            catch (Exception e) when (e is HttpRequestException or JsonException)
            {
                Console.WriteLine($"No se pudo consultar Pagos: {e.Message}");
            }

            await Task.Delay(intervalo, stoppingToken);
        }
    }

    private async Task ConsultarPagosAsync(string url, CancellationToken token)
    {
        List<PagoConsultado>? pagos = await httpClient.GetFromJsonAsync<List<PagoConsultado>>(url, token);

        foreach (PagoConsultado pago in pagos ?? [])
        {
            if (pago.Estado != "Acreditado")
                continue;

            try
            {
                await logicaReserva.ConvertirEnVenta(pago.IdReserva, pago.Id);
                Console.WriteLine($"La reserva {pago.IdReserva} pasó a venta con el pago #{pago.Id} (polling)");
            }
            catch (VentaYaRegistradaException)
            {
            }
            catch (OperacionInvalidaException e)
            {
                Console.WriteLine($"No se pudo registrar la venta del pago #{pago.Id}: {e.Message}");
            }
        }
    }

    private record PagoConsultado(int Id, int IdReserva, string Estado);
}
