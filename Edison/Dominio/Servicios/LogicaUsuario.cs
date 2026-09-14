using Dominio.Administradores;
using Dominio.Excepciones;
using Dominio.Modelos;

namespace Dominio.Servicios;

public class LogicaUsuario(AdministradorDeUsuarios administrador)
{
    private readonly object _lock = new();

    public Usuario CrearCuenta(Usuario usuario)
    {
        lock (_lock)
        {
            if (administrador.ObtenerUsuario(usuario.Nombre) != null)
                throw new UsuarioExistenteException("Ya existe un usuario con ese nombre.");

            return administrador.AgregarUsuario(usuario);
        }
    }

    public Usuario ElUsuarioEsValido(Usuario usuario)
    {
        var usuarioEncontrado = administrador.ObtenerUsuario(usuario.Nombre);

        if (usuarioEncontrado == null)
            throw new CredencialesInvalidasException("Usuario no encontrado.");

        if (usuarioEncontrado.Contrasena != usuario.Contrasena)
            throw new CredencialesInvalidasException("Contraseña incorrecta.");

        return usuarioEncontrado;
    }
}