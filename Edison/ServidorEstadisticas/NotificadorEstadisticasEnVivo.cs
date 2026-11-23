using System.Collections.Concurrent;
using System.Threading.Channels;
using ServidorEstadisticas.Modelos;

namespace ServidorEstadisticas;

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

    public void Desuscribirse(string modelo, Guid id)
    {
        if (suscriptores.TryGetValue(modelo, out ConcurrentDictionary<Guid, ChannelWriter<EstadisticaModelo>>? porModelo))
            porModelo.TryRemove(id, out _);
    }

    public void Publicar(string modelo, EstadisticaModelo estadistica)
    {
        if (!suscriptores.TryGetValue(modelo, out ConcurrentDictionary<Guid, ChannelWriter<EstadisticaModelo>>? porModelo))
            return;

        foreach (ChannelWriter<EstadisticaModelo> writer in porModelo.Values)
            writer.TryWrite(estadistica);
    }
}
