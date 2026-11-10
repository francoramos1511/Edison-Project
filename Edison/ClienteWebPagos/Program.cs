using ClienteWebPagos;
using Microsoft.Extensions.Configuration;

IConfiguration configuracion = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json", optional: true)
    .AddEnvironmentVariables()
    .Build();

using HttpClient cliente = new HttpClient { BaseAddress = new Uri(configuracion.LeerObligatoria("ServidorUrl")) };

bool continuar = true;
while (continuar)
{
    Console.WriteLine();
    Console.WriteLine("=== Cliente web de pagos EDISON ===");
    Console.WriteLine("1. Login");
    Console.WriteLine("2. Logout");
    Console.WriteLine("3. Ver catalogo");
    Console.WriteLine("4. Ver catalogo en tiempo real");
    Console.WriteLine("5. Mis reservas");
    Console.WriteLine("6. Pagar reserva");
    Console.WriteLine("7. Mis pagos");
    Console.WriteLine("8. Salir");
    Console.Write("Opcion: ");
    string? opcion = Console.ReadLine();

    if (opcion is null)
        break;

    switch (opcion)
    {
        case "1":
        case "2":
        case "3":
        case "4":
        case "5":
        case "6":
        case "7":
            Console.WriteLine("Opcion no implementada todavia.");
            break;

        case "8":
            continuar = false;
            break;

        default:
            Console.WriteLine("Opcion invalida.");
            break;
    }
}
