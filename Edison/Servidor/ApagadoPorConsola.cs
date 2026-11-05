namespace Servidor;

// Mantiene el comando "salir" de los obligatorios anteriores: al escribirlo se apaga el host
// de forma controlada (el ServidorTcp desconecta a los clientes y espera sus tareas).
public class ApagadoPorConsola(IHostApplicationLifetime ciclo) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        Console.WriteLine("Puede escribir \"salir\" en cualquier momento para cerrar el servidor de forma controlada (se desconectarán todos los clientes).");

        // Console.ReadLine bloquea, así que se lee en el pool de hilos y no se espera a la
        // lectura si el host ya se está apagando por otro motivo (Ctrl+C, docker stop).
        Task<bool> lectura = Task.Run(SeEscribioSalirEnConsola, CancellationToken.None);
        Task completada = await Task.WhenAny(lectura, Task.Delay(Timeout.Infinite, stoppingToken));

        if (completada == lectura && await lectura)
        {
            Console.WriteLine("Cerrando servidor...");
            ciclo.StopApplication();
        }
    }

    private static bool SeEscribioSalirEnConsola()
    {
        string? comandoConsola;
        while ((comandoConsola = Console.ReadLine()) != null)
        {
            if (comandoConsola.Trim().Equals("salir", StringComparison.OrdinalIgnoreCase))
                return true;

            Console.WriteLine("Comando no reconocido. Escriba \"salir\" para apagar el servidor.");
        }

        // Sin consola (por ejemplo en Docker sin stdin) no hay nada que leer.
        return false;
    }
}
