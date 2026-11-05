WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

WebApplication app = builder.Build();

app.MapGet("/health", () => Results.Ok(new { estado = "ok", servicio = "pagos" }));

await app.RunAsync();
