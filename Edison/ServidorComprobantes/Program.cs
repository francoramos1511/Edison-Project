using Microsoft.Extensions.Hosting;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);

IHost host = builder.Build();

Console.WriteLine("ServidorComprobantes iniciado. Presione Ctrl+C para cerrar.");

await host.RunAsync();

Console.WriteLine("ServidorComprobantes apagado.");
