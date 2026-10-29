using Common;
using MySqlConnector;

namespace Dominio.Database;

public class FabricaDeConexiones
{
    private readonly string connectionString;

    public FabricaDeConexiones(SettingsManager settings)
    {
        MySqlConnectionStringBuilder builder = new MySqlConnectionStringBuilder
        {
            Server = settings.LeerConfig(BaseDeDatosConfig.ClaveHost),
            Port = uint.Parse(settings.LeerConfig(BaseDeDatosConfig.ClavePuerto)),
            Database = settings.LeerConfig(BaseDeDatosConfig.ClaveNombre),
            UserID = settings.LeerConfig(BaseDeDatosConfig.ClaveUsuario),
            Password = settings.LeerConfig(BaseDeDatosConfig.ClaveContrasena),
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