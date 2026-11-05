using Mensajeria;
using RabbitMQ.Client;

namespace ServidorEstadisticas;

public class ConsumidorEstadisticasHost(ConexionRabbitMQ conexionRabbit, RepositorioEstadisticas repositorio)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        IConnection conexion = await conexionRabbit.ObtenerAsync();
        ConsumidorEstadisticas consumidor = new ConsumidorEstadisticas(conexion, repositorio);
        await consumidor.ConsumirAsync(stoppingToken);
    }
}
