using ServidorEstadisticas.Grpc;

namespace ServidorEstadisticas;

// Implementa el contrato definido en Protos/estadisticas.proto. Las dos RPCs se completan en los
// proximos commits (ObtenerEstadisticasModelo y ObtenerEstadisticasGenerales).
public class EstadisticasGrpcService(RepositorioEstadisticas repositorio, NotificadorEstadisticasEnVivo notificador)
    : EstadisticasGrpc.EstadisticasGrpcBase
{
}
