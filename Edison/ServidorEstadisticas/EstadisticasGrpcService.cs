using System.Threading.Channels;
using Grpc.Core;
using ServidorEstadisticas.Grpc;
using ServidorEstadisticas.Modelos;

namespace ServidorEstadisticas;

public class EstadisticasGrpcService(RepositorioEstadisticas repositorio, NotificadorEstadisticasEnVivo notificador)
    : EstadisticasGrpc.EstadisticasGrpcBase
{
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

        EstadisticasGeneralesResponse respuesta = new EstadisticasGeneralesResponse
        {
            CantidadTotalVentas = filtrado.Sum(m => m.CantidadVentasAcreditadas),
            FacturacionGeneral = (double)filtrado.Sum(m => m.TotalFacturado)
        };
        respuesta.RankingModelos.AddRange(filtrado.Select(m => MapearRespuesta(m.Modelo, m)));

        return respuesta;
    }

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
