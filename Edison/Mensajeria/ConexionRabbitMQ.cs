using Microsoft.Extensions.Configuration;
using RabbitMQ.Client;

namespace Mensajeria;

public class ConexionRabbitMQ(IConfiguration configuracion, string nombreCliente) : IAsyncDisposable
{
    public const string ClaveHost = "RABBITMQ_HOST";
    public const string ClavePuerto = "RABBITMQ_PORT";
    public const string ClaveUsuario = "RABBITMQ_USER";
    public const string ClaveContrasena = "RABBITMQ_PASSWORD";

    private readonly SemaphoreSlim lockConexion = new(1, 1);
    private IConnection? conexion;

    public async Task<IConnection> ObtenerAsync()
    {
        await lockConexion.WaitAsync();
        try
        {
            if (conexion != null)
                return conexion;

            ConnectionFactory factory = new ConnectionFactory
            {
                HostName = configuracion.LeerObligatoria(ClaveHost),
                Port = int.Parse(configuracion.LeerObligatoria(ClavePuerto)),
                UserName = configuracion.LeerObligatoria(ClaveUsuario),
                Password = configuracion.LeerObligatoria(ClaveContrasena),
                ClientProvidedName = nombreCliente
            };

            conexion = await factory.CreateConnectionAsync();
            Console.WriteLine($"Conectado a RabbitMQ en {factory.HostName}:{factory.Port}");
            return conexion;
        }
        finally
        {
            lockConexion.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (conexion == null)
            return;

        await conexion.CloseAsync();
        conexion.Dispose();
    }
}
