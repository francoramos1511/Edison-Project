using System.Text;
using System.Text.Json;
using Common.Eventos;
using RabbitMQ.Client;

namespace Servidor;

// Publica los eventos del Servidor en el exchange topic "edison.eventos".
// Para que ningún evento se pierda (SP2):
//  - el exchange es durable: sobrevive a un reinicio del broker;
//  - cada mensaje es persistente: el broker lo guarda en disco;
//  - mandatory: si ninguna cola está vinculada a esa routing key, el broker lo devuelve
//    en vez de descartarlo en silencio;
//  - publisher confirms: BasicPublishAsync espera a que el broker confirme que guardó
//    el mensaje, y lanza una excepción si no pudo.
// Quien llama a PublicarAsync recibe esa excepción y decide qué hacer.
public class PublicadorEventos(ConexionRabbitMQ conexionRabbit) : IAsyncDisposable
{
    // Un canal no debe usarse desde varias tareas a la vez, y el Servidor publica
    // desde las tareas de muchos clientes TCP: el semáforo hace que publiquen de a una.
    private readonly SemaphoreSlim lockCanal = new(1, 1);
    private IChannel? canal;

    public async Task PublicarAsync(string routingKey, EventoBase evento)
    {
        // Se serializa con el tipo real (ReservaConfirmada, VentaRegistrada...) para
        // que el JSON incluya todos sus campos y no solo los de EventoBase.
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

        // Declarar es idempotente: si el exchange ya existe con los mismos atributos, no pasa
        // nada. Los consumidores lo declaran igual, porque no se sabe quién arranca primero.
        await canal.ExchangeDeclareAsync(
            exchange: RutasEventos.Exchange,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false);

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
