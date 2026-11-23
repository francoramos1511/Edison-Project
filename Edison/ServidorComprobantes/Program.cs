using Mensajeria;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ServidorComprobantes;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);

builder.Services.AddSingleton(sp => new ConexionRabbitMQ(sp.GetRequiredService<IConfiguration>(), "edison-comprobantes"));
builder.Services.AddSingleton<GeneradorDeComprobantes>();
builder.Services.AddHostedService<ConsumidorComprobantesHost>();

IHost host = builder.Build();

Console.WriteLine("ServidorComprobantes iniciado. Presione Ctrl+C para cerrar.");

await host.RunAsync();

Console.WriteLine("ServidorComprobantes apagado.");
