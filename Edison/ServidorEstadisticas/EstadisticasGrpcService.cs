using System.Threading.Channels;
using Grpc.Core;
using ServidorEstadisticas.Grpc;
using ServidorEstadisticas.Modelos;

namespace ServidorEstadisticas;

// Implementa el contrato definido en Protos/estadisticas.proto.
public class EstadisticasGrpcService(RepositorioEstadisticas repositorio, NotificadorEstadisticasEnVivo notificador)
    : EstadisticasGrpc.EstadisticasGrpcBase
{
    // CA1: manda el snapshot inicial y despues se queda suscripto, reenviando cada actualizacion
    // que NotificadorEstadisticasEnVivo publique para este modelo, hasta que el cliente corte.
    public override async Task ObtenerEstadisticasModelo(
        ModeloRequest request, IServerStreamWriter<EstadisticaModeloResponse> responseStream, ServerCallContext context)
    {
        EstadisticaModelo? actual = await repositorio.ObtenerPorModeloAsync(request.Modelo);
        await responseStream.WriteAsync(MapearRespuesta(request.Modelo, actual));

        (Guid id, ChannelReader<EstadisticaModelo> lector) = notificador.Suscribirse(request.Modelo);
        try
        {
            await foreach (EstadisticaModelo actualizacion in lector.ReadAllAsync(context.CancellationToken))
                await responseStream.WriteAsync(MapearRespuesta(request.Modelo, actualizacion));
        }
        catch (OperationCanceledException)
        {
            // El cliente corto la conexion (o el servidor se esta apagando); es la salida normal.
        }
        finally
        {
            notificador.Desuscribirse(request.Modelo, id);
        }
    }

    // CA2: estadisticas generales, con filtros opcionales sobre el ranking. El conjunto es chico
    // (un modelo de auto por fila), asi que filtrar en memoria sobre lo que ya trajo el repositorio
    // es mas simple que armar el WHERE dinamico en SQL, sin perder rendimiento real.
    public override async Task<EstadisticasGeneralesResponse> ObtenerEstadisticasGenerales(
        FiltroGeneralesRequest request, ServerCallContext context)
    {
        EstadisticasGenerales generales = await repositorio.ObtenerGeneralesAsync();
        IEnumerable<EstadisticaModelo> ranking = generales.RankingModelos;

        if (request.HasModeloContiene)
            ranking = ranking.Where(m => m.Modelo.Contains(request.ModeloContiene, StringComparison.OrdinalIgnoreCase));

        if (request.HasMinimoVentas)
            ranking = ranking.Where(m => m.CantidadVentasAcreditadas >= request.MinimoVentas);

        List<EstadisticaModelo> filtrado = ranking.ToList();

        // Los totales se recalculan sobre el subconjunto filtrado: si el admin filtra, espera ver
        // los totales de lo que esta mirando, no los totales globales del negocio.
        EstadisticasGeneralesResponse respuesta = new EstadisticasGeneralesResponse
        {
            CantidadTotalVentas = filtrado.Sum(m => m.CantidadVentasAcreditadas),
            FacturacionGeneral = (double)filtrado.Sum(m => m.TotalFacturado)
        };
        respuesta.RankingModelos.AddRange(filtrado.Select(m => MapearRespuesta(m.Modelo, m)));

        return respuesta;
    }

    // Si el modelo todavia no tiene reservas ni ventas no es un error: puede existir en el
    // catalogo y simplemente no tener movimientos todavia, asi que se manda en cero.
    private static EstadisticaModeloResponse MapearRespuesta(string modelo, EstadisticaModelo? estadistica)
    {
        return new EstadisticaModeloResponse
        {
            Modelo = modelo,
            CantidadReservasConfirmadas = estadistica?.CantidadReservasConfirmadas ?? 0,
            CantidadVentasAcreditadas = estadistica?.CantidadVentasAcreditadas ?? 0,
            TotalFacturado = estadistica is null ? 0 : (double)estadistica.TotalFacturado
        };
    }
}
