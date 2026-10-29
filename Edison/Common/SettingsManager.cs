using System.Collections.Specialized;
using System.Configuration;

namespace Common;

public class SettingsManager
{
    public string LeerConfig(string clave)
    {
        try
        {
            NameValueCollection appSettings = ConfigurationManager.AppSettings;
            return Environment.GetEnvironmentVariable(clave) ?? appSettings[clave] ?? string.Empty;
        }
        catch (Exception e)
        {
            Console.WriteLine($"No se encontró un valor para la clave {clave}");
            return string.Empty;
        }
    }
}