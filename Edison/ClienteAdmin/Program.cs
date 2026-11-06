using ClienteAdmin;
using Grpc.Net.Client;
using Microsoft.Extensions.Configuration;
using ServidorEstadisticas.Grpc;

IConfiguration configuracion = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json", optional: true)
    .AddEnvironmentVariables()
    .Build();

string url = configuracion.LeerObligatoria("EstadisticasGrpcUrl");
using GrpcChannel canal = GrpcChannel.ForAddress(url);
EstadisticasGrpc.EstadisticasGrpcClient cliente = new EstadisticasGrpc.EstadisticasGrpcClient(canal);

bool continuar = true;
while (continuar)
{
    Console.WriteLine();
    Console.WriteLine("=== Cliente administrativo EDISON ===");
    Console.WriteLine("1. Ver estadisticas en vivo de un modelo (CA1)");
    Console.WriteLine("2. Ver estadisticas generales (CA2)");
    Console.WriteLine("3. Salir");
    Console.Write("Opcion: ");
    string? opcion = Console.ReadLine();

    switch (opcion)
    {
        case "1":
            // TODO: CA1 (se completa en un proximo commit)
            break;

        case "2":
            FiltroGeneralesRequest filtro = PedirFiltrosGenerales();
            // TODO: llamar a ObtenerEstadisticasGenerales (se completa en el proximo commit)
            break;

        case "3":
            continuar = false;
            break;

        default:
            Console.WriteLine("Opcion invalida.");
            break;
    }
}

// CA2: los dos filtros son opcionales. Si se dejan vacios, no se setean en el mensaje proto3 y el
// servidor los trata como ausentes (HasModeloContiene/HasMinimoVentas en false).
static FiltroGeneralesRequest PedirFiltrosGenerales()
{
    FiltroGeneralesRequest filtro = new FiltroGeneralesRequest();

    Console.Write("Filtrar por texto que contenga el modelo (vacio = sin filtro): ");
    string? modeloContiene = Console.ReadLine();
    if (!string.IsNullOrWhiteSpace(modeloContiene))
        filtro.ModeloContiene = modeloContiene;

    Console.Write("Filtrar por minimo de ventas acreditadas (vacio = sin filtro): ");
    string? minimoVentasTexto = Console.ReadLine();
    if (int.TryParse(minimoVentasTexto, out int minimoVentas))
        filtro.MinimoVentas = minimoVentas;

    return filtro;
}
