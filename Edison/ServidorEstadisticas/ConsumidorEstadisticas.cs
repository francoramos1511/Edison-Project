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
                await repositorio.RegistrarReservaConfirmadaAsync(evento.EventoId, evento.Modelo);
                break;

            case RutasEventos.VentaRegistrada:
                VentaRegistrada venta = Leer<VentaRegistrada>(json);
                await repositorio.RegistrarVentaAsync(venta.EventoId, venta.Modelo, venta.Importe);
                break;

            default:
                Console.WriteLine($"[estadisticas] Evento no reconocido: {routingKey}");
                break;
        }
    }
}
