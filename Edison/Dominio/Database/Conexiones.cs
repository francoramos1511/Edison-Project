using Common;
using MySqlConnector;

namespace Dominio.Database;

public class FabricaDeConexiones
{
    private readonly string connectionString;

    public FabricaDeConexiones(SettingsManager settings) : this(settings.LeerConfig)
    {
    }

    public FabricaDeConexiones(Func<string, string> leerConfig)
    {
        MySqlConnectionStringBuilder builder = new MySqlConnectionStringBuilder
        {
            Server = leerConfig(BaseDeDatosConfig.ClaveHost),
            Port = uint.Parse(leerConfig(BaseDeDatosConfig.ClavePuerto)),
            Database = leerConfig(BaseDeDatosConfig.ClaveNombre),
            UserID = leerConfig(BaseDeDatosConfig.ClaveUsuario),
            Password = leerConfig(BaseDeDatosConfig.ClaveContrasena),
        };
        connectionString = builder.ConnectionString;
    }

    public async Task<MySqlConnection> AbrirConexionAsync()
    {
        MySqlConnection conexion = new MySqlConnection(connectionString);
        await conexion.OpenAsync();
        return conexion;
    }
}