namespace Servidor;

public static class ConfiguracionExtensions
{
    // Lee una clave de appsettings.json o de una variable de entorno con el mismo nombre
    // (las variables de entorno pisan al json). Falla al arrancar si falta, en vez de
    // seguir con un valor vacío.
    public static string LeerObligatoria(this IConfiguration configuracion, string clave)
    {
        string? valor = configuracion[clave];
        if (string.IsNullOrWhiteSpace(valor))
            throw new InvalidOperationException(
                $"Falta la clave de configuración \"{clave}\" (en appsettings.json o como variable de entorno).");
        return valor;
    }
}
