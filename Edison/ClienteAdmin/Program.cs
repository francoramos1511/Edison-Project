using ClienteAdmin;
using Grpc.Net.Client;
using Microsoft.Extensions.Configuration;
using ServidorEstadisticas.Grpc;

IConfiguration configuracion = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json", optional: true)
    .AddEnvironmentVariables()
    .Build();

string url = configuracion.LeerObligatoria("EstadisticasGrpcUrl");
using GrpcChannel canal = GrpcChannel.ForAddress(url);
EstadisticasGrpc.EstadisticasGrpcClient cliente = new EstadisticasGrpc.EstadisticasGrpcClient(canal);

Console.WriteLine("Cliente administrativo de EDISON");
Console.WriteLine("Presione Enter para salir.");
Console.ReadLine();
