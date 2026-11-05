using System.Text.Json;
using Common.Eventos;
using Mensajeria;
using RabbitMQ.Client;
using ServidorComprobantes.Modelos;

namespace ServidorComprobantes;

public class ConsumidorComprobantes(IConnection conexion, GeneradorDeComprobantes generador)
    : ConsumidorBase(conexion, RutasEventos.ColaComprobantes, RutasEventos.SuscripcionesPorCola[RutasEventos.ColaComprobantes])
{
    protected override async Task ProcesarAsync(string routingKey, string json)
    {
        switch (routingKey)
        {
            case RutasEventos.VentaRegistrada:
                VentaRegistrada venta = Leer<VentaRegistrada>(json);
                ValidarModelo(venta.Modelo);

                ComprobanteVenta comprobante = new ComprobanteVenta
                {
                    IdReserva = venta.IdReserva,
                    IdPago = venta.IdPago,
                    Usuario = venta.Usuario,
                    Modelo = venta.Modelo,
                    Importe = venta.Importe,
                    Fecha = venta.Fecha
                };
                await generador.GenerarAsync(comprobante);
                break;

            default:
                Console.WriteLine($"[comprobantes] Evento no reconocido: {routingKey}");
                break;
        }
    }

    // Si falta Modelo, descartamos el evento (JsonException) en vez de que ConsumidorBase lo
    // reencole para siempre sin que nunca pueda generarse el comprobante.
    private static void ValidarModelo(string? modelo)
    {
        if (string.IsNullOrWhiteSpace(modelo))
            throw new JsonException("El evento no trae el campo Modelo.");
    }
}
