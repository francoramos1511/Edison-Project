using Microsoft.Extensions.Configuration;

namespace ClienteWebPagos;

public static class ConfiguracionExtensions
{
    public static string LeerObligatoria(this IConfiguration configuracion, string clave)
    {
        string? valor = configuracion[clave];
        if (string.IsNullOrWhiteSpace(valor))
            throw new InvalidOperationException(
                $"Falta la clave de configuración \"{clave}\" (en appsettings.json o como variable de entorno).");
        return valor;
    }
}
