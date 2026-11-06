using ClienteAdmin;
using Grpc.Core;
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

    // null = fin de stdin (Ctrl+D, o contenedor sin stdin): no hay mas entrada posible, asi que se sale
    // en vez de quedar en un loop infinito de "Opcion invalida".
    if (opcion is null)
        break;

    switch (opcion)
    {
        case "1":
            Console.Write("Modelo a consultar: ");
            string? modeloConsulta = Console.ReadLine()?.Trim();
            if (string.IsNullOrWhiteSpace(modeloConsulta))
            {
                Console.WriteLine("Debe ingresar un modelo.");
                break;
            }

            using (CancellationTokenSource cts = new CancellationTokenSource())
            {
                Task esperarEnter = Task.Run(() =>
                {
                    Console.ReadLine();
                    cts.Cancel();
                });

                try
                {
                    using AsyncServerStreamingCall<EstadisticaModeloResponse> llamada =
                        cliente.ObtenerEstadisticasModelo(new ModeloRequest { Modelo = modeloConsulta },
                            cancellationToken: cts.Token);

                    Console.WriteLine(
                        $"Mostrando estadisticas en vivo de \"{modeloConsulta}\". Presione Enter para volver al menu.");
                    await foreach (EstadisticaModeloResponse actualizacion in llamada.ResponseStream.ReadAllAsync(cts.Token))
                        ImprimirEstadisticaModelo(actualizacion);
                }
                catch (RpcException ex) when (ex.StatusCode == StatusCode.Cancelled)
                {
                    // El usuario presiono Enter: se cancela el stream y se vuelve al menu.
                }
                catch (RpcException ex)
                {
                    Console.WriteLine($"Error de comunicacion con el servidor: {ex.Status.Detail}");
                }

                // Si el stream termino por otro motivo (error, o el servidor lo cerro), esperarEnter
                // sigue bloqueada en Console.ReadLine(). Hay que esperarla antes de volver al menu: si
                // no, se queda con la proxima linea que escriba el usuario y llama a Cancel sobre un
                // CTS ya liberado. Asi nunca hay dos lecturas de Console.In a la vez.
                if (!esperarEnter.IsCompleted)
                    Console.WriteLine("El stream se cerro. Presione Enter para volver al menu.");
                await esperarEnter;
            }
            break;

        case "2":
            FiltroGeneralesRequest filtro = PedirFiltrosGenerales();
            try
            {
                EstadisticasGeneralesResponse generales = await cliente.ObtenerEstadisticasGeneralesAsync(filtro);

                Console.WriteLine();
                Console.WriteLine($"Ventas totales: {generales.CantidadTotalVentas}");
                Console.WriteLine($"Facturacion general: {generales.FacturacionGeneral:F2}");
                Console.WriteLine("Ranking de modelos:");
                foreach (EstadisticaModeloResponse modelo in generales.RankingModelos)
                    ImprimirEstadisticaModelo(modelo);
            }
            catch (RpcException ex)
            {
                Console.WriteLine($"Error de comunicacion con el servidor: {ex.Status.Detail}");
            }
            break;

        case "3":
            continuar = false;
            break;

        default:
            Console.WriteLine("Opcion invalida.");
            break;
    }
}

static void ImprimirEstadisticaModelo(EstadisticaModeloResponse estadistica)
{
    Console.WriteLine(
        $"  {estadistica.Modelo,-25} reservas: {estadistica.CantidadReservasConfirmadas,-6} " +
        $"ventas: {estadistica.CantidadVentasAcreditadas,-6} facturado: {estadistica.TotalFacturado:F2}");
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
