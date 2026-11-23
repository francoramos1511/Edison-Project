using Dominio.Database;
using Mensajeria;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using ServidorEstadisticas;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
IConfiguration configuracion = builder.Configuration;

// gRPC necesita HTTP/2. Sin TLS no hay negociacion ALPN, asi que con Http1AndHttp2 Kestrel cae a
// HTTP/1.1 solamente y las llamadas gRPC fallan con HTTP_1_1_REQUIRED. Por eso el endpoint es Http2
// puro (h2c, prior knowledge), que es justo lo que usa GrpcChannel con una URL http://.
// /health sigue disponible, pero solo por HTTP/2 (ej: curl --http2-prior-knowledge).
builder.WebHost.ConfigureKestrel(opciones =>
{
    opciones.ConfigureEndpointDefaults(endpoint => endpoint.Protocols = HttpProtocols.Http2);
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
