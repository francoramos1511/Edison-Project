using Dominio.Database;
using Mensajeria;
using ServidorPagos;
using ServidorPagos.Modelos;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

IConfiguration configuracion = builder.Configuration;

builder.Services.AddSingleton(new FabricaDeConexiones(configuracion.LeerObligatoria));
builder.Services.AddSingleton(sp => new ConexionRabbitMQ(sp.GetRequiredService<IConfiguration>(), "edison-pagos"));
builder.Services.AddSingleton<RepositorioPagos>();
builder.Services.AddSingleton<NotificadorWebhookPagos>();
builder.Services.AddHostedService<ConsumidorPagosHost>();

WebApplication app = builder.Build();

app.MapGet("/health", () => Results.Ok(new { estado = "ok", servicio = "pagos" }));

RouteGroupBuilder api = app.MapGroup("/api/pagos");

api.MapPost("/", async (SolicitudPago solicitud, RepositorioPagos repositorio) =>
    await repositorio.RegistrarPagoAsync(solicitud.IdReserva) is Pago pago
        ? Results.Created($"/api/pagos/{pago.Id}", pago)
        : Results.Problem("La reserva no existe, no está confirmada, ya tiene un pago pendiente o ya tiene un pago acreditado.",
            statusCode: StatusCodes.Status409Conflict));

api.MapPost("/{id:int}/procesar", async (int id, SolicitudProcesamiento solicitud, RepositorioPagos repositorio,
    NotificadorWebhookPagos notificador) =>

{
    Pago? pago = await repositorio.ObtenerPagoAsync(id);
    if (pago == null)
        return Results.NotFound();
    if (pago.Estado != EstadoPago.Pendiente)
        return Results.Problem("El pago ya fue procesado.", statusCode: StatusCodes.Status409Conflict);

    Pago procesado = await repositorio.ProcesarPagoAsync(id, solicitud.Acreditar);
    if (procesado.Estado == EstadoPago.Acreditado)
        notificador.NotificarAsync(procesado);
    return Results.Ok(procesado);
});

api.MapGet("/{id:int}", async (int id, RepositorioPagos repositorio) =>
    await repositorio.ObtenerPagoAsync(id) is Pago pago ? Results.Ok(pago) : Results.NotFound());

api.MapGet("/", async (int? idReserva, string? usuario, RepositorioPagos repositorio) =>
    Results.Ok(await repositorio.ObtenerPagosAsync(null, idReserva, usuario)));

await app.RunAsync();

record SolicitudPago(int IdReserva);

record SolicitudProcesamiento(bool Acreditar);