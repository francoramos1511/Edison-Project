using System.Text.Json;
using Common.Eventos;
using Mensajeria;
using RabbitMQ.Client;
using ServidorEstadisticas.Modelos;

namespace ServidorEstadisticas;

public class ConsumidorEstadisticas(IConnection conexion, RepositorioEstadisticas repositorio, NotificadorEstadisticasEnVivo notificador)
    : ConsumidorBase(conexion, RutasEventos.ColaEstadisticas, RutasEventos.SuscripcionesPorCola[RutasEventos.ColaEstadisticas])
{
    protected override async Task ProcesarAsync(string routingKey, string json)
    {
        switch (routingKey)
        {
            case RutasEventos.ReservaConfirmada:
                ReservaConfirmada evento = Leer<ReservaConfirmada>(json);
                ValidarModelo(evento.Modelo);
                PublicarSiCorresponde(evento.Modelo, await repositorio.RegistrarReservaConfirmadaAsync(evento.EventoId, evento.Modelo));
                break;

            case RutasEventos.VentaRegistrada:
                VentaRegistrada venta = Leer<VentaRegistrada>(json);
                ValidarModelo(venta.Modelo);
                PublicarSiCorresponde(venta.Modelo, await repositorio.RegistrarVentaAsync(venta.EventoId, venta.Modelo, venta.Importe));
                break;

            default:
                Console.WriteLine($"[estadisticas] Evento no reconocido: {routingKey}");
                break;
        }
    }

    private void PublicarSiCorresponde(string modelo, EstadisticaModelo? actualizado)
    {
        if (actualizado is not null)
            notificador.Publicar(modelo, actualizado);
    }

    private static void ValidarModelo(string? modelo)
    {
        if (string.IsNullOrWhiteSpace(modelo))
            throw new JsonException("El evento no trae el campo Modelo.");
    }
}
