using Dominio.Administradores;
using Dominio.Modelos;

namespace Dominio.Servicios;

public class LogicaUsuario
{
    private readonly AdministradorDeUsuarios _administrador;

    public Usuario ElUsuarioEsValido(Usuario usuario)
    {
        var usuarioEncontrado = _administrador
            .ObtenerTodosLosUsuarios()
            .FirstOrDefault(u => u.Nombre == usuario.Nombre 
                                 && u.Contrasena == usuario.Contrasena );

        if (usuarioEncontrado == null)
            throw new Exception("Usuario no encontrado.");

        return !ValidarContraseña(usuario.Contrasena, usuarioEncontrado.Contrasena) ? throw new Exception("Contraseña incorrecta.") : usuarioEncontrado;
    }

    private bool ValidarContraseña(string usuarioContrasena, string usuarioEncontradoContrasena)
    {
        return usuarioContrasena == usuarioEncontradoContrasena;
    }
}