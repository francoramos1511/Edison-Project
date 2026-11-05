using System.Text;
using System.Text.Json;
using Common.Eventos;
using Mensajeria;
using RabbitMQ.Client;

namespace Servidor;

public class PublicadorEventos(ConexionRabbitMQ conexionRabbit) : IAsyncDisposable
{
    private readonly SemaphoreSlim lockCanal = new(1, 1);
    private IChannel? canal;

    public async Task PublicarAsync(string routingKey, EventoBase evento)
    {
        byte[] cuerpo = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(evento, evento.GetType()));

        BasicProperties propiedades = new BasicProperties
        {
            Persistent = true,
            ContentType = "application/json",
            MessageId = evento.EventoId.ToString()
        };

        await lockCanal.WaitAsync();
        try
        {
            IChannel canalAbierto = await ObtenerCanalAsync();
            await canalAbierto.BasicPublishAsync(
                exchange: RutasEventos.Exchange,
                routingKey: routingKey,
                mandatory: true,
                basicProperties: propiedades,
                body: cuerpo);
        }
        finally
        {
            lockCanal.Release();
        }
    }

    private async Task<IChannel> ObtenerCanalAsync()
    {
        if (canal is { IsOpen: true })
            return canal;

        IConnection conexion = await conexionRabbit.ObtenerAsync();
        canal = await conexion.CreateChannelAsync(new CreateChannelOptions(
            publisherConfirmationsEnabled: true,
            publisherConfirmationTrackingEnabled: true));

        await canal.ExchangeDeclareAsync(
            exchange: RutasEventos.Exchange,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false);

        foreach ((string cola, string[] routingKeys) in RutasEventos.SuscripcionesPorCola)
        {
            await canal.QueueDeclareAsync(
                queue: cola,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: new Dictionary<string, object?> { { "x-queue-type", "quorum" } });

            foreach (string routingKey in routingKeys)
                await canal.QueueBindAsync(cola, RutasEventos.Exchange, routingKey);
        }

        return canal;
    }

    public async ValueTask DisposeAsync()
    {
        if (canal == null)
            return;

        await canal.CloseAsync();
        canal.Dispose();
    }
}
