using Dominio.Database;
using Dominio.Excepciones;
using Dominio.Modelos;
using MySqlConnector;

namespace Dominio.Administradores;

public class AdministradorDeUsuarios(FabricaDeConexiones fabrica)
{
    public async Task<Usuario> AgregarUsuario(Usuario usuario)
    {
        await using MySqlConnection conexion = await fabrica.AbrirConexionAsync();
        await using MySqlCommand comando = conexion.CreateCommand();
        comando.CommandText = "INSERT INTO usuarios (nombre, contrasena) VALUES (@nombre, @contrasena)";
        comando.Parameters.AddWithValue("@nombre", usuario.Nombre);
        comando.Parameters.AddWithValue("@contrasena", usuario.Contrasena);

        try
        {
            await comando.ExecuteNonQueryAsync();
        }
        catch (MySqlException ex)
        {
            throw new UsuarioExistenteException("Ya existe un usuario con ese nombre.");
        }

        return usuario;
    }

    public async Task<Usuario?> ObtenerUsuario(string nombreDeUsuario)
    {
        await using MySqlConnection conexion = await fabrica.AbrirConexionAsync();
        await using MySqlCommand comando = conexion.CreateCommand();
        comando.CommandText = "SELECT contrasena FROM usuarios WHERE nombre = @nombre";
        comando.Parameters.AddWithValue("@nombre", nombreDeUsuario);

        object? contrasena = await comando.ExecuteScalarAsync();
        return contrasena == null ? null : new Usuario { Nombre = nombreDeUsuario, Contrasena = (string)contrasena };
    }
}