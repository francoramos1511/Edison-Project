using Grpc.Core;
using ServidorEstadisticas.Grpc;
using ServidorEstadisticas.Modelos;

namespace ServidorEstadisticas;

// Implementa el contrato definido en Protos/estadisticas.proto.
public class EstadisticasGrpcService(RepositorioEstadisticas repositorio, NotificadorEstadisticasEnVivo notificador)
    : EstadisticasGrpc.EstadisticasGrpcBase
{
    // CA1, parte 1: el snapshot inicial. La parte "en vivo" (suscribirse a los cambios) se agrega
    // en el proximo commit.
    public override async Task ObtenerEstadisticasModelo(
        ModeloRequest request, IServerStreamWriter<EstadisticaModeloResponse> responseStream, ServerCallContext context)
    {
        EstadisticaModelo? actual = await repositorio.ObtenerPorModeloAsync(request.Modelo);
        await responseStream.WriteAsync(MapearRespuesta(request.Modelo, actual));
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
