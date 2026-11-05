using Dominio.Database;
using Mensajeria;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using ServidorEstadisticas;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
IConfiguration configuracion = builder.Configuration;

// gRPC necesita HTTP/2; sin esto el endpoint queda en HTTP/1 solamente y las llamadas gRPC fallan.
// Http1AndHttp2 permite que /health (HTTP/1.1) y el servicio gRPC convivan en el mismo puerto.
builder.WebHost.ConfigureKestrel(opciones =>
{
    opciones.ConfigureEndpointDefaults(endpoint => endpoint.Protocols = HttpProtocols.Http1AndHttp2);
});

builder.Services.AddSingleton(new FabricaDeConexiones(configuracion.LeerObligatoria));
builder.Services.AddSingleton(sp => new ConexionRabbitMQ(sp.GetRequiredService<IConfiguration>(), "edison-estadisticas"));
builder.Services.AddSingleton<RepositorioEstadisticas>();
builder.Services.AddSingleton<NotificadorEstadisticasEnVivo>();
builder.Services.AddHostedService<ConsumidorEstadisticasHost>();
builder.Services.AddGrpc();

WebApplication app = builder.Build();

app.MapGet("/health", () => Results.Ok(new { estado = "ok", servicio = "estadisticas" }));
app.MapGrpcService<EstadisticasGrpcService>();

await app.RunAsync();
