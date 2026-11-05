using Common;
using Dominio.Administradores;
using Dominio.Database;
using Dominio.Servicios;
using Servidor;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
SettingsManager settings = new SettingsManager();

builder.Services.AddSingleton(settings);
builder.Services.AddSingleton(new FabricaDeConexiones(settings));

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

    logicaReserva.ConfigurarTiempoDeEspera(int.Parse(settings.LeerConfig(ServidorConfig.ClaveTiempoDeEsperaDeReserva)));

    string carpetaComprobantes = settings.LeerConfig(ServidorConfig.ClaveCarpetaComprobantes);
    if (!string.IsNullOrWhiteSpace(carpetaComprobantes))
        logicaReserva.ConfigurarCarpetaComprobantes(carpetaComprobantes);

    return logicaReserva;
});

builder.Services.AddSingleton<AccionesMenu>();
builder.Services.AddHostedService<ServidorTcp>();

WebApplication app = builder.Build();
await app.RunAsync();
