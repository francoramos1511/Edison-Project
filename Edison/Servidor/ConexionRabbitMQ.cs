using RabbitMQ.Client;

namespace Servidor;

// Una sola conexión a RabbitMQ para todo el Servidor. Abrir una conexión AMQP es caro
// (handshake TCP, negociación, autenticación), así que se abre una vez por aplicación
// y cada uno que publica usa su propio canal dentro de ella.
// Se abre la primera vez que alguien la pide, no al arrancar el Servidor.
public class ConexionRabbitMQ(IConfiguration configuracion) : IAsyncDisposable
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
            // Si la red se corta, RabbitMQ.Client reconecta solo la misma conexión
            // (recuperación automática, activada por defecto): no hace falta crear otra.
            if (conexion != null)
                return conexion;

            ConnectionFactory factory = new ConnectionFactory
            {
                HostName = configuracion.LeerObligatoria(ClaveHost),
                Port = int.Parse(configuracion.LeerObligatoria(ClavePuerto)),
                UserName = configuracion.LeerObligatoria(ClaveUsuario),
                Password = configuracion.LeerObligatoria(ClaveContrasena),
                // Nombre con el que aparece la conexión en la interfaz web (localhost:15672).
                ClientProvidedName = "edison-servidor"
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

    // El host la cierra al apagarse, porque está registrada como singleton.
    public async ValueTask DisposeAsync()
    {
        if (conexion == null)
            return;

        await conexion.CloseAsync();
        conexion.Dispose();
    }
}
