using Mensajeria;
using Microsoft.Extensions.Hosting;
using RabbitMQ.Client;

namespace ServidorComprobantes;

public class ConsumidorComprobantesHost(ConexionRabbitMQ conexionRabbit, GeneradorDeComprobantes generador)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        IConnection conexion = await conexionRabbit.ObtenerAsync();
        ConsumidorComprobantes consumidor = new ConsumidorComprobantes(conexion, generador);
        await consumidor.ConsumirAsync(stoppingToken);
    }
}
