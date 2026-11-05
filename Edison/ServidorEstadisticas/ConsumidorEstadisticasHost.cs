using Mensajeria;
using RabbitMQ.Client;

namespace ServidorEstadisticas;

public class ConsumidorEstadisticasHost(
    ConexionRabbitMQ conexionRabbit, RepositorioEstadisticas repositorio, NotificadorEstadisticasEnVivo notificador)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        IConnection conexion = await conexionRabbit.ObtenerAsync();
        ConsumidorEstadisticas consumidor = new ConsumidorEstadisticas(conexion, repositorio, notificador);
        await consumidor.ConsumirAsync(stoppingToken);
    }
}
