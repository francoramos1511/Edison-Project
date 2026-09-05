using Dominio.Administradores;
using Dominio.Modelos;

namespace Dominio.Servicios;

public class LogicaUsuario(AdministradorDeUsuarios administrador)
{
    public Usuario ElUsuarioEsValido(Usuario usuario)
    {
        var usuarioEncontrado = administrador.ObtenerUsuario(usuario.Nombre);

        if (usuarioEncontrado == null)
            throw new Exception("Usuario no encontrado.");

        if (usuarioEncontrado.Contrasena != usuario.Contrasena)
            throw new Exception("Contraseña incorrecta.");

        return usuarioEncontrado;
    }
}