using Dominio.Database;
using Dominio.Modelos;
using MySqlConnector;

namespace Dominio.Administradores;

public class AdministradorSesion(FabricaDeConexiones fabrica)
{
    public async Task<Sesion> IniciarSesion(Usuario usuario)
    {
        Sesion? sesionExistente = await UsuarioYaInicioSesion(usuario);
        if (sesionExistente != null)
            return sesionExistente;

        await using MySqlConnection conexion = await fabrica.AbrirConexionAsync();
        await using MySqlCommand comando = conexion.CreateCommand();
        comando.CommandText = "INSERT INTO sesiones (nombre_usuario) VALUES (@nombreUsuario)";
        comando.Parameters.AddWithValue("@nombreUsuario", usuario.Nombre);
        await comando.ExecuteNonQueryAsync();

        return new Sesion
        {
            Id = (int)comando.LastInsertedId,
            UsuarioQueInicioSesion = usuario
        };
    }

    public async Task CerrarSesion(int id)
    {
        await using MySqlConnection conexion = await fabrica.AbrirConexionAsync();
        await using MySqlCommand comando = conexion.CreateCommand();
        comando.CommandText = "DELETE FROM sesiones WHERE id = @id";
        comando.Parameters.AddWithValue("@id", id);
        await comando.ExecuteNonQueryAsync();
    }

    public async Task<bool> ExisteSesion(int id)
    {
        return await ObtenerUsuario(id) != null;
    }

    public async Task<Sesion?> UsuarioYaInicioSesion(Usuario usuario)
    {
        await using MySqlConnection conexion = await fabrica.AbrirConexionAsync();
        await using MySqlCommand comando = conexion.CreateCommand();
        comando.CommandText = "SELECT id FROM sesiones WHERE nombre_usuario = @nombreUsuario";
        comando.Parameters.AddWithValue("@nombreUsuario", usuario.Nombre);

        object? id = await comando.ExecuteScalarAsync();
        return id == null ? null : new Sesion { Id = Convert.ToInt32(id), UsuarioQueInicioSesion = usuario };
    }

    public async Task<Usuario?> ObtenerUsuario(int id)
    {
        await using MySqlConnection conexion = await fabrica.AbrirConexionAsync();
        await using MySqlCommand comando = conexion.CreateCommand();
        comando.CommandText = "SELECT nombre_usuario FROM sesiones WHERE id = @id";
        comando.Parameters.AddWithValue("@id", id);

        object? nombre = await comando.ExecuteScalarAsync();
        return nombre == null ? null : new Usuario { Nombre = (string)nombre };
    }
}