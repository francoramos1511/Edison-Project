using Common.Eventos;
using Mensajeria;
using RabbitMQ.Client;

namespace ServidorPagos;

public class ConsumidorPagos(IConnection conexion, RepositorioPagos repositorio)
    : ConsumidorBase(conexion, RutasEventos.ColaPagos, RutasEventos.SuscripcionesPorCola[RutasEventos.ColaPagos])
{
    protected override async Task ProcesarAsync(string routingKey, string json)
    {
        switch (routingKey)
        {
            case RutasEventos.ReservaConfirmada:
                await repositorio.GuardarReservaConfirmadaAsync(Leer<ReservaConfirmada>(json));
                break;

            case RutasEventos.ReservaCancelada:
                await repositorio.CancelarReservaAsync(Leer<ReservaCancelada>(json).IdReserva);
                break;

            case RutasEventos.ReservaRechazada:
                await repositorio.RechazarReservaAsync(Leer<ReservaRechazada>(json).IdReserva);
                break;

            default:
                Console.WriteLine($"[pagos] Evento no reconocido: {routingKey}");
                break;
        }
    }
}