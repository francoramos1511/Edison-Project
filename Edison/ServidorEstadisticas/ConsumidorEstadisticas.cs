using System.Text.Json;
using Common.Eventos;
using Mensajeria;
using RabbitMQ.Client;

namespace ServidorEstadisticas;

public class ConsumidorEstadisticas(IConnection conexion, RepositorioEstadisticas repositorio)
    : ConsumidorBase(conexion, RutasEventos.ColaEstadisticas, RutasEventos.SuscripcionesPorCola[RutasEventos.ColaEstadisticas])
{
    protected override async Task ProcesarAsync(string routingKey, string json)
    {
        switch (routingKey)
        {
            case RutasEventos.ReservaConfirmada:
                ReservaConfirmada evento = Leer<ReservaConfirmada>(json);
                ValidarModelo(evento.Modelo);
                await repositorio.RegistrarReservaConfirmadaAsync(evento.EventoId, evento.Modelo);
                break;

            case RutasEventos.VentaRegistrada:
                VentaRegistrada venta = Leer<VentaRegistrada>(json);
                ValidarModelo(venta.Modelo);
                await repositorio.RegistrarVentaAsync(venta.EventoId, venta.Modelo, venta.Importe);
                break;

            default:
                Console.WriteLine($"[estadisticas] Evento no reconocido: {routingKey}");
                break;
        }
    }

    // System.Text.Json no valida que Modelo venga; si falta, MySQL lo rechaza y ConsumidorBase
    // lo reencolaría para siempre. Como JsonException, ConsumidorBase lo descarta.
    private static void ValidarModelo(string? modelo)
    {
        if (string.IsNullOrWhiteSpace(modelo))
            throw new JsonException("El evento no trae el campo Modelo.");
    }
}
