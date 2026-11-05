using System.Text;
using System.Text.Json;
using Common.Eventos;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Mensajeria;

public abstract class ConsumidorBase(IConnection conexion, string nombreCola, params string[] routingKeys)
{
    protected abstract Task ProcesarAsync(string routingKey, string json);

    protected static T Leer<T>(string json) where T : EventoBase
    {
        return JsonSerializer.Deserialize<T>(json) ?? throw new JsonException("El evento llegó vacío.");
    }

    public async Task ConsumirAsync(CancellationToken token)
    {
        await using IChannel canal = await conexion.CreateChannelAsync(cancellationToken: token);

        await canal.ExchangeDeclareAsync(
            exchange: RutasEventos.Exchange,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            cancellationToken: token);

        await canal.QueueDeclareAsync(
            queue: nombreCola,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: new Dictionary<string, object?> { { "x-queue-type", "quorum" } },
            cancellationToken: token);

        foreach (string routingKey in routingKeys)
            await canal.QueueBindAsync(nombreCola, RutasEventos.Exchange, routingKey, cancellationToken: token);

        await canal.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, cancellationToken: token);

        AsyncEventingBasicConsumer consumidor = new AsyncEventingBasicConsumer(canal);
        consumidor.ReceivedAsync += async (_, ea) =>
        {
            string json = Encoding.UTF8.GetString(ea.Body.ToArray());
            try
            {
                await ProcesarAsync(ea.RoutingKey, json);
                await canal.BasicAckAsync(deliveryTag: ea.DeliveryTag, multiple: false);
            }
            catch (JsonException e)
            {
                Console.WriteLine($"[{nombreCola}] Evento '{ea.RoutingKey}' con formato inválido, se descarta: {e.Message}");
                await canal.BasicNackAsync(deliveryTag: ea.DeliveryTag, multiple: false, requeue: false);
            }
            catch (Exception e)
            {
                Console.WriteLine($"[{nombreCola}] No se pudo procesar '{ea.RoutingKey}', vuelve a la cola: {e.Message}");
                await canal.BasicNackAsync(deliveryTag: ea.DeliveryTag, multiple: false, requeue: true);
            }
        };

        await canal.BasicConsumeAsync(queue: nombreCola, autoAck: false, consumer: consumidor, cancellationToken: token);
        Console.WriteLine($"[{nombreCola}] Escuchando: {string.Join(", ", routingKeys)}");

        try
        {
            await Task.Delay(Timeout.Infinite, token);
        }
        catch (OperationCanceledException)
        {
        }
    }
}
