using Common;
using Dominio.Administradores;
using Dominio.Database;
using Dominio.Servicios;
using Mensajeria;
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

builder.Services.AddSingleton<AccionesMenu>();
builder.Services.AddHostedService<ServidorTcp>();

WebApplication app = builder.Build();

app.Services.GetRequiredService<NotificadorEventos>();

app.MapGet("/health", () => Results.Ok(new { estado = "ok" }));

await app.RunAsync();
