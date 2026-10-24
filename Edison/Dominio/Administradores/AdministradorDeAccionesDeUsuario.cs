using Dominio.Database;
using Dominio.Modelos;
using MySqlConnector;

namespace Dominio.Administradores;

public class AdministradorDeAccionesDeUsuario(FabricaDeConexiones fabrica)
{
    public async Task<AccionDeUsuario> AgregarAccion(AccionDeUsuario accion)
    {
        await using MySqlConnection conexion = await fabrica.AbrirConexionAsync();
        await using MySqlCommand comando = conexion.CreateCommand();
        comando.CommandText = "INSERT INTO acciones_de_usuario (nombre_usuario, tipo, detalle, fecha) " +
                              "VALUES (@usuario, @tipo, @detalle, @fecha)";
        comando.Parameters.AddWithValue("@usuario", accion.UsuarioQueRealizoAccion.Nombre);
        comando.Parameters.AddWithValue("@tipo", accion.Tipo.ToString());
        comando.Parameters.AddWithValue("@detalle", accion.Detalle);
        comando.Parameters.AddWithValue("@fecha", accion.Fecha);
        await comando.ExecuteNonQueryAsync();

        accion.Id = (int)comando.LastInsertedId;
        return accion;
    }

    public async Task<List<AccionDeUsuario>> ObtenerAccionesDeUsuario(string nombreDeUsuario)
    {
        await using MySqlConnection conexion = await fabrica.AbrirConexionAsync();
        await using MySqlCommand comando = conexion.CreateCommand();
        comando.CommandText = "SELECT * FROM acciones_de_usuario WHERE nombre_usuario = @usuario ORDER BY id";
        comando.Parameters.AddWithValue("@usuario", nombreDeUsuario);

        await using MySqlDataReader lector = await comando.ExecuteReaderAsync();
        List<AccionDeUsuario> acciones = new();
        while (await lector.ReadAsync())
            acciones.Add(new AccionDeUsuario
            {
                Id = lector.GetInt32("id"),
                Tipo = Enum.Parse<TipoDeAccion>(lector.GetString("tipo")),
                Detalle = lector["detalle"] as string,
                Fecha = lector.GetDateTime("fecha"),
                UsuarioQueRealizoAccion = new Usuario { Nombre = nombreDeUsuario }
            });
        return acciones;
    }
}