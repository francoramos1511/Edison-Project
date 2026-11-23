using Mensajeria;
using RabbitMQ.Client;

namespace ServidorPagos;

public class ConsumidorPagosHost(ConexionRabbitMQ conexionRabbit, RepositorioPagos repositorio) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        IConnection conexion = await conexionRabbit.ObtenerAsync();
        ConsumidorPagos consumidor = new ConsumidorPagos(conexion, repositorio);
        await consumidor.ConsumirAsync(stoppingToken);
    }
}