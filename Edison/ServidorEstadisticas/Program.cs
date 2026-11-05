using Dominio.Database;
using Mensajeria;
using ServidorEstadisticas;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
IConfiguration configuracion = builder.Configuration;

builder.Services.AddSingleton(new FabricaDeConexiones(configuracion.LeerObligatoria));
builder.Services.AddSingleton(sp => new ConexionRabbitMQ(sp.GetRequiredService<IConfiguration>(), "edison-estadisticas"));
builder.Services.AddSingleton<RepositorioEstadisticas>();
builder.Services.AddHostedService<ConsumidorEstadisticasHost>();

WebApplication app = builder.Build();

app.MapGet("/health", () => Results.Ok(new { estado = "ok", servicio = "estadisticas" }));

await app.RunAsync();
