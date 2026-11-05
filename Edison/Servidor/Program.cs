using Common;
using Dominio.Administradores;
using Dominio.Database;
using Dominio.Servicios;
using Servidor;

// La configuración sale de appsettings.json, y cada clave se puede pisar con una variable
// de entorno del mismo nombre (así la configura docker-compose).
WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
IConfiguration configuracion = builder.Configuration;

builder.Services.AddSingleton(new FabricaDeConexiones(configuracion.LeerObligatoria));

builder.Services.AddSingleton<AdministradorDeUsuarios>();
builder.Services.AddSingleton<AdministradorSesion>();
builder.Services.AddSingleton<AdministradorDeAccionesDeUsuario>();
builder.Services.AddSingleton<AdministradorDeModelos>();
builder.Services.AddSingleton<AdministradorDeReservas>();

// Un único lock compartido por LogicaModelo y LogicaReserva. Todo lo que use estas lógicas
// (el TCP y después la API web) tiene que recibir estas mismas instancias.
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

// Una sola conexión a RabbitMQ para todo el Servidor, y el publicador de eventos que la usa.
builder.Services.AddSingleton<ConexionRabbitMQ>();
builder.Services.AddSingleton<PublicadorEventos>();

builder.Services.AddSingleton<AccionesMenu>();
builder.Services.AddHostedService<ServidorTcp>();

WebApplication app = builder.Build();

// Para comprobar que la parte HTTP del servidor está levantada (Postman, docker, etc.).
app.MapGet("/health", () => Results.Ok(new { estado = "ok" }));

await app.RunAsync();
