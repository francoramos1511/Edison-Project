using Dominio.Administradores;
using Dominio.Excepciones;
using Dominio.Modelos;

namespace Dominio.Servicios;

public class LogicaUsuario(AdministradorDeUsuarios administrador)
{
    public async Task<Usuario> CrearCuenta(Usuario usuario)
    {
        if (await administrador.ObtenerUsuario(usuario.Nombre) != null)
            throw new UsuarioExistenteException("Ya existe un usuario con ese nombre.");

        return await administrador.AgregarUsuario(usuario);
    }

    public async Task<Usuario> ElUsuarioEsValido(Usuario usuario)
    {
        var usuarioEncontrado = await administrador.ObtenerUsuario(usuario.Nombre);

        if (usuarioEncontrado == null)
            throw new CredencialesInvalidasException("Usuario no encontrado.");

        if (usuarioEncontrado.Contrasena != usuario.Contrasena)
            throw new CredencialesInvalidasException("Contraseña incorrecta.");

        return usuarioEncontrado;
    }
}