using System.Text;
using Common;
using Dominio.Administradores;
using Dominio.Database;
using Dominio.Servicios;
using Mensajeria;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Servidor;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
IConfiguration configuracion = builder.Configuration;

builder.Services.AddSingleton(new FabricaDeConexiones(configuracion.LeerObligatoria));

builder.Services.AddSingleton<AdministradorDeUsuarios>();
builder.Services.AddSingleton<AdministradorSesion>();
builder.Services.AddSingleton<AdministradorDeAccionesDeUsuario>();
builder.Services.AddSingleton<AdministradorDeModelos>();
builder.Services.AddSingleton<AdministradorDeReservas>();

// LogicaModelo y LogicaReserva deben compartir este lock: no crear otras instancias de ellas.
SemaphoreSlim lockModelosYReservas = new(1, 1);

builder.Services.AddSingleton<LogicaUsuario>();
builder.Services.AddSingleton<LogicaHistorial>();
builder.Services.AddSingleton<LogicaSesion>();
builder.Services.AddSingleton(sp => new LogicaModelo(
    sp.GetRequiredService<AdministradorDeModelos>(),
    sp.GetRequiredService<AdministradorDeReservas>(),
    sp.GetRequiredService<LogicaHistorial>(),
    lockModelosYReservas));
builder.Services.AddSingleton(sp =>
{
    LogicaReserva logicaReserva = new LogicaReserva(
        sp.GetRequiredService<AdministradorDeReservas>(),
        sp.GetRequiredService<AdministradorDeModelos>(),
        sp.GetRequiredService<LogicaHistorial>(),
        lockModelosYReservas);

    logicaReserva.ConfigurarTiempoDeEspera(
        int.Parse(configuracion.LeerObligatoria(ServidorConfig.ClaveTiempoDeEsperaDeReserva)));

    string? carpetaComprobantes = configuracion[ServidorConfig.ClaveCarpetaComprobantes];
    if (!string.IsNullOrWhiteSpace(carpetaComprobantes))
        logicaReserva.ConfigurarCarpetaComprobantes(carpetaComprobantes);

    return logicaReserva;
});

builder.Services.AddSingleton(sp => new ConexionRabbitMQ(sp.GetRequiredService<IConfiguration>(), "edison-servidor"));
builder.Services.AddSingleton<PublicadorEventos>();
builder.Services.AddSingleton<NotificadorEventos>();
builder.Services.AddSingleton<NotificadorCatalogo>();

builder.Services.AddSingleton<AccionesMenu>();
builder.Services.AddHostedService<ServidorTcp>();
builder.Services.AddHostedService<PollingPagos>();

SymmetricSecurityKey claveJwt =
    new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuracion.LeerObligatoria(ApiWeb.ClaveJwt)));
builder.Services.AddSingleton(claveJwt);
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opciones => opciones.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = false,
        ValidateAudience = false,
        IssuerSigningKey = claveJwt
    });
builder.Services.AddAuthorization();

WebApplication app = builder.Build();

app.Services.GetRequiredService<NotificadorEventos>();

app.UseAuthentication();
app.UseAuthorization();
app.UseWebSockets();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/health", () => Results.Ok(new { estado = "ok" }));
app.MapApiWeb();
app.MapWebhookPagos();

app.Map("/ws/catalogo", async (HttpContext contexto, NotificadorCatalogo notificador) =>
{
    if (!contexto.WebSockets.IsWebSocketRequest)
        return Results.BadRequest();

    await notificador.AtenderAsync(await contexto.WebSockets.AcceptWebSocketAsync(), contexto.RequestAborted);
    return Results.Empty;
});

await app.RunAsync();