using Microsoft.Extensions.Configuration;

namespace ClienteAdmin;

// Copia local de Mensajeria.ConfiguracionExtensions.LeerObligatoria: ClienteAdmin no usa RabbitMQ,
// asi que no tiene sentido depender de Mensajeria (que arrastra RabbitMQ.Client) solo por esta
// funcion de una linea.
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
