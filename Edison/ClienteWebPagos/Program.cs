using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Text.Json;
using ClienteWebPagos;
using Common.Eventos;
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

    try
    {
        switch (opcion)
        {
            case "1":
                await IniciarSesionAsync(cliente);
                break;

            case "2":
                CerrarSesion(cliente);
                break;

            case "3":
                await MostrarCatalogoAsync(cliente);
                break;

            case "4":
                await SeguirCatalogoAsync(cliente);
                break;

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
    catch (HttpRequestException e)
    {
        Console.WriteLine($"No se pudo comunicar con el servidor: {e.Message}");
    }
}

static async Task IniciarSesionAsync(HttpClient cliente)
{
    Console.Write("Usuario: ");
    string? nombre = Console.ReadLine()?.Trim();
    Console.Write("Contrasena: ");
    string? contrasena = Console.ReadLine();

    if (string.IsNullOrWhiteSpace(nombre) || string.IsNullOrEmpty(contrasena))
    {
        Console.WriteLine("Debe ingresar usuario y contrasena.");
        return;
    }

    using HttpResponseMessage respuesta =
        await cliente.PostAsJsonAsync("/api/login", new { Nombre = nombre, Contrasena = contrasena });

    if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
    {
        Console.WriteLine("Usuario o contrasena incorrectos.");
        return;
    }

    respuesta.EnsureSuccessStatusCode();
    RespuestaLogin login = (await respuesta.Content.ReadFromJsonAsync<RespuestaLogin>())!;
    cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.Token);
    Console.WriteLine($"Sesion iniciada como {nombre}.");
}

static void CerrarSesion(HttpClient cliente)
{
    if (cliente.DefaultRequestHeaders.Authorization is null)
    {
        Console.WriteLine("No hay una sesion iniciada.");
        return;
    }

    cliente.DefaultRequestHeaders.Authorization = null;
    Console.WriteLine("Sesion cerrada.");
}

static async Task MostrarCatalogoAsync(HttpClient cliente)
{
    List<ModeloCatalogo> modelos = await cliente.GetFromJsonAsync<List<ModeloCatalogo>>("/api/modelos") ?? [];

    if (modelos.Count == 0)
    {
        Console.WriteLine("No hay modelos en el catalogo.");
        return;
    }

    Console.WriteLine($"{"Modelo",-30} {"Precio",12} {"Disponibles",12}");
    foreach (ModeloCatalogo modelo in modelos)
        Console.WriteLine($"{modelo.Modelo,-30} {modelo.Precio,12:F2} {modelo.UnidadesDisponibles,12}");
}

static async Task SeguirCatalogoAsync(HttpClient cliente)
{
    Uri direccion = new Uri(new Uri(cliente.BaseAddress!.AbsoluteUri.Replace("http", "ws")), "/ws/catalogo");
    using ClientWebSocket socket = new ClientWebSocket();
    try
    {
        await socket.ConnectAsync(direccion, CancellationToken.None);
    }
    catch (WebSocketException e)
    {
        Console.WriteLine($"No se pudo conectar al catalogo en tiempo real: {e.Message}");
        return;
    }

    await MostrarCatalogoAsync(cliente);
    Console.WriteLine("Mostrando cambios de precio y disponibilidad. Presione Enter para volver al menu.");

    using CancellationTokenSource cts = new CancellationTokenSource();
    Task recepcion = RecibirCambiosAsync(socket, cts.Token);

    Console.ReadLine();
    cts.Cancel();
    await recepcion;
}

static async Task RecibirCambiosAsync(ClientWebSocket socket, CancellationToken token)
{
    JsonSerializerOptions opcionesJson = new JsonSerializerOptions(JsonSerializerDefaults.Web);
    byte[] buffer = new byte[4096];

    try
    {
        while (true)
        {
            using MemoryStream mensaje = new MemoryStream();
            WebSocketReceiveResult resultado;
            do
            {
                resultado = await socket.ReceiveAsync(buffer, token);
                if (resultado.MessageType == WebSocketMessageType.Close)
                {
                    Console.WriteLine("El servidor cerro la conexion. Presione Enter para volver al menu.");
                    return;
                }

                mensaje.Write(buffer, 0, resultado.Count);
            } while (!resultado.EndOfMessage);

            VehiculoModificado? cambio = JsonSerializer.Deserialize<VehiculoModificado>(mensaje.ToArray(), opcionesJson);
            if (cambio is null)
                continue;

            Console.WriteLine(cambio.Eliminado
                ? $"[{DateTime.Now:HH:mm:ss}] {cambio.Modelo} fue eliminado del catalogo"
                : $"[{DateTime.Now:HH:mm:ss}] {cambio.Modelo}: precio {cambio.Precio:F2}, disponibles {cambio.UnidadesDisponibles}");
        }
    }
    catch (OperationCanceledException)
    {
    }
    catch (WebSocketException e)
    {
        Console.WriteLine($"Se perdio la conexion con el servidor: {e.Message}. Presione Enter para volver al menu.");
    }
}

record RespuestaLogin(string Token);

record ModeloCatalogo(string Modelo, decimal Precio, int UnidadesDisponibles);
