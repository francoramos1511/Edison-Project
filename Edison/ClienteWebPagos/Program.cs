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
    bool sesionIniciada = cliente.DefaultRequestHeaders.Authorization is not null;
    Console.WriteLine(sesionIniciada ? "1. Logout" : "1. Login");
    Console.WriteLine("2. Ver catalogo");
    Console.WriteLine("3. Ver catalogo en tiempo real");
    Console.WriteLine("4. Mis reservas");
    Console.WriteLine("5. Pagar reserva");
    Console.WriteLine("6. Mis pagos");
    Console.WriteLine("7. Salir");
    Console.Write("Opcion: ");
    string? opcion = Console.ReadLine();

    if (opcion is null)
        break;

    try
    {
        switch (opcion)
        {
            case "1" when sesionIniciada:
                CerrarSesion(cliente);
                break;

            case "1":
                await IniciarSesionAsync(cliente);
                break;

            case "2":
                await MostrarCatalogoAsync(cliente);
                break;

            case "3":
                await SeguirCatalogoAsync(cliente);
                break;

            case "4":
                await MostrarReservasAsync(cliente);
                break;

            case "5":
                await PagarReservaAsync(cliente);
                break;

            case "6":
                await MostrarPagosAsync(cliente);
                break;

            case "7":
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
    cliente.DefaultRequestHeaders.Authorization = null;
    Console.WriteLine("Sesion cerrada.");
}

static async Task MostrarCatalogoAsync(HttpClient cliente)
{
    ImprimirCatalogo(await ObtenerCatalogoAsync(cliente));
}

static async Task<List<ModeloCatalogo>> ObtenerCatalogoAsync(HttpClient cliente)
{
    return await cliente.GetFromJsonAsync<List<ModeloCatalogo>>("/api/modelos") ?? [];
}

static void ImprimirCatalogo(List<ModeloCatalogo> modelos)
{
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

    List<ModeloCatalogo> modelos = await ObtenerCatalogoAsync(cliente);
    DibujarCatalogoEnVivo(modelos, null);

    Task recepcion = RecibirCambiosAsync(socket, modelos);

    Console.ReadLine();
    await CerrarConexionAsync(socket);
    await recepcion;
}

static void DibujarCatalogoEnVivo(List<ModeloCatalogo> modelos, string? ultimoCambio)
{
    if (!Console.IsOutputRedirected)
        Console.Clear();

    Console.WriteLine("=== Catalogo en tiempo real ===");
    ImprimirCatalogo(modelos);
    Console.WriteLine();
    if (ultimoCambio is not null)
        Console.WriteLine(ultimoCambio);
    Console.WriteLine("Presione Enter para volver al menu.");
}

static void AplicarCambio(List<ModeloCatalogo> modelos, VehiculoModificado cambio)
{
    int indice = modelos.FindIndex(modelo => modelo.Modelo == cambio.Modelo);

    if (cambio.Eliminado)
    {
        if (indice >= 0)
            modelos.RemoveAt(indice);
        return;
    }

    ModeloCatalogo actualizado = new ModeloCatalogo(cambio.Modelo, cambio.Precio, cambio.UnidadesDisponibles);
    if (indice >= 0)
        modelos[indice] = actualizado;
    else
        modelos.Add(actualizado);
}

static async Task CerrarConexionAsync(ClientWebSocket socket)
{
    if (socket.State != WebSocketState.Open)
        return;

    try
    {
        await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "Cliente cerrando", CancellationToken.None);
    }
    catch (WebSocketException)
    {
    }
}

static async Task RecibirCambiosAsync(ClientWebSocket socket, List<ModeloCatalogo> modelos)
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
                resultado = await socket.ReceiveAsync(buffer, CancellationToken.None);
                if (resultado.MessageType == WebSocketMessageType.Close)
                {
                    if (socket.State == WebSocketState.CloseReceived)
                    {
                        await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "Cierre recibido",
                            CancellationToken.None);
                        Console.WriteLine("El servidor cerro la conexion. Presione Enter para volver al menu.");
                    }

                    return;
                }

                mensaje.Write(buffer, 0, resultado.Count);
            } while (!resultado.EndOfMessage);

            VehiculoModificado? cambio = JsonSerializer.Deserialize<VehiculoModificado>(mensaje.ToArray(), opcionesJson);
            if (cambio is null)
                continue;

            AplicarCambio(modelos, cambio);
            DibujarCatalogoEnVivo(modelos, cambio.Eliminado
                ? $"Ultimo cambio [{DateTime.Now:HH:mm:ss}]: {cambio.Modelo} fue eliminado del catalogo"
                : $"Ultimo cambio [{DateTime.Now:HH:mm:ss}]: {cambio.Modelo} - precio {cambio.Precio:F2}, disponibles {cambio.UnidadesDisponibles}");
        }
    }
    catch (WebSocketException e)
    {
        Console.WriteLine($"Se perdio la conexion con el servidor: {e.Message}. Presione Enter para volver al menu.");
    }
}

static async Task MostrarReservasAsync(HttpClient cliente)
{
    if (!HaySesion(cliente))
        return;

    using HttpResponseMessage respuesta = await cliente.GetAsync("/api/reservas");
    if (SesionVencida(cliente, respuesta))
        return;

    respuesta.EnsureSuccessStatusCode();
    List<ReservaUsuario> reservas = await respuesta.Content.ReadFromJsonAsync<List<ReservaUsuario>>() ?? [];

    if (reservas.Count == 0)
    {
        Console.WriteLine("No tiene reservas.");
        return;
    }

    Console.WriteLine($"{"#",-6} {"Modelo",-30} {"Precio",12} {"Estado",-12}");
    foreach (ReservaUsuario reserva in reservas)
        Console.WriteLine($"{reserva.Id,-6} {reserva.Modelo,-30} {reserva.Precio,12:F2} {reserva.Estado,-12}");
}

static async Task PagarReservaAsync(HttpClient cliente)
{
    if (!HaySesion(cliente))
        return;

    Console.Write("Numero de reserva a pagar: ");
    if (!int.TryParse(Console.ReadLine(), out int idReserva))
    {
        Console.WriteLine("Debe ingresar un numero de reserva.");
        return;
    }

    using HttpResponseMessage respuesta = await cliente.PostAsync($"/api/reservas/{idReserva}/pagos", null);
    if (SesionVencida(cliente, respuesta))
        return;

    switch (respuesta.StatusCode)
    {
        case HttpStatusCode.Created:
            PagoUsuario pago = (await respuesta.Content.ReadFromJsonAsync<PagoUsuario>())!;
            Console.WriteLine($"Pago #{pago.Id} solicitado por {pago.Monto:F2}. Queda {pago.Estado} hasta que se procese.");
            break;

        case HttpStatusCode.NotFound:
            Console.WriteLine("No tiene una reserva con ese numero.");
            break;

        case HttpStatusCode.Conflict:
            Problema? problema = await respuesta.Content.ReadFromJsonAsync<Problema>();
            Console.WriteLine($"No se pudo solicitar el pago: {problema?.Detail}");
            break;

        default:
            respuesta.EnsureSuccessStatusCode();
            break;
    }
}

static async Task MostrarPagosAsync(HttpClient cliente)
{
    if (!HaySesion(cliente))
        return;

    using HttpResponseMessage respuesta = await cliente.GetAsync("/api/pagos");
    if (SesionVencida(cliente, respuesta))
        return;

    respuesta.EnsureSuccessStatusCode();
    List<PagoUsuario> pagos = await respuesta.Content.ReadFromJsonAsync<List<PagoUsuario>>() ?? [];

    if (pagos.Count == 0)
    {
        Console.WriteLine("No tiene pagos.");
        return;
    }

    Console.WriteLine($"{"#",-6} {"Reserva",-8} {"Monto",12} {"Estado",-12} {"Fecha",-19}");
    foreach (PagoUsuario pago in pagos)
        Console.WriteLine(
            $"{pago.Id,-6} {pago.IdReserva,-8} {pago.Monto,12:F2} {pago.Estado,-12} {pago.Fecha:yyyy-MM-dd HH:mm:ss}");
}

static bool HaySesion(HttpClient cliente)
{
    if (cliente.DefaultRequestHeaders.Authorization is not null)
        return true;

    Console.WriteLine("Primero debe iniciar sesion (opcion 1).");
    return false;
}

static bool SesionVencida(HttpClient cliente, HttpResponseMessage respuesta)
{
    if (respuesta.StatusCode != HttpStatusCode.Unauthorized)
        return false;

    cliente.DefaultRequestHeaders.Authorization = null;
    Console.WriteLine("La sesion vencio. Inicie sesion de nuevo (opcion 1).");
    return true;
}

record RespuestaLogin(string Token);

record ReservaUsuario(int Id, string Modelo, decimal Precio, string Estado);

record PagoUsuario(int Id, int IdReserva, decimal Monto, string Estado, DateTime Fecha);

record Problema(string? Detail);

record ModeloCatalogo(string Modelo, decimal Precio, int UnidadesDisponibles);
