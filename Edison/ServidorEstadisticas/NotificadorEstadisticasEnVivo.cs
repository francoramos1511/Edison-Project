using System.Collections.Concurrent;
using System.Threading.Channels;
using ServidorEstadisticas.Modelos;

namespace ServidorEstadisticas;

// Hub en memoria: un cliente gRPC se suscribe a un modelo puntual y recibe, por ese canal, cada
// actualizacion que ConsumidorEstadisticas publique para ese modelo (ver Publicar). Vive como
// singleton en el contenedor de DI, asi que es compartido por todas las conexiones del proceso.
public class NotificadorEstadisticasEnVivo
{
    // Sin distinguir mayusculas: el snapshot inicial sale de MySQL (WHERE modelo = @modelo, que con la
    // collation por defecto no distingue mayusculas), asi que la suscripcion en vivo tiene que matchear
    // igual. Si no, "corolla" recibe el snapshot de "Corolla" pero nunca sus actualizaciones.
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<Guid, ChannelWriter<EstadisticaModelo>>> suscriptores =
        new(StringComparer.OrdinalIgnoreCase);

    public (Guid Id, ChannelReader<EstadisticaModelo> Lector) Suscribirse(string modelo)
    {
        Channel<EstadisticaModelo> canal = Channel.CreateUnbounded<EstadisticaModelo>();
        Guid id = Guid.NewGuid();

        ConcurrentDictionary<Guid, ChannelWriter<EstadisticaModelo>> porModelo =
            suscriptores.GetOrAdd(modelo, _ => new ConcurrentDictionary<Guid, ChannelWriter<EstadisticaModelo>>());
        porModelo[id] = canal.Writer;

        return (id, canal.Reader);
    }

    // Se llama cuando el cliente gRPC se desconecta (cancelacion del stream), para no dejar
    // canales huerfanos acumulandose en memoria.
    public void Desuscribirse(string modelo, Guid id)
    {
        if (suscriptores.TryGetValue(modelo, out ConcurrentDictionary<Guid, ChannelWriter<EstadisticaModelo>>? porModelo))
            porModelo.TryRemove(id, out _);
    }

    // Lo llama ConsumidorEstadisticas despues de persistir un cambio. Si nadie esta suscripto a
    // ese modelo, no hace nada (no hay costo por tener estadisticas en vivo sin clientes mirando).
    public void Publicar(string modelo, EstadisticaModelo estadistica)
    {
        if (!suscriptores.TryGetValue(modelo, out ConcurrentDictionary<Guid, ChannelWriter<EstadisticaModelo>>? porModelo))
            return;

        foreach (ChannelWriter<EstadisticaModelo> writer in porModelo.Values)
            writer.TryWrite(estadistica);
    }
}
