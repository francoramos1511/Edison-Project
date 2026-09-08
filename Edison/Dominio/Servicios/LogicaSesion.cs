using Dominio.Administradores;
using Dominio.Modelos;

namespace Dominio.Servicios;

public class LogicaSesion(AdministradorSesion administradorSesion, LogicaUsuario logicaUsuario, LogicaHistorial logicaHistorial)
{
    public Sesion IniciarSesion(Usuario usuario)
    {
        var usuarioValidado = logicaUsuario.ElUsuarioEsValido(usuario);
        var sesion = administradorSesion.IniciarSesion(usuarioValidado);
        logicaHistorial.RegistrarAccion(usuarioValidado, TipoDeAccion.InicioDeSesion);
        return sesion;
    }

    public void CerrarSesion(string llave)
    {
        if (!LaLlaveEsCorrecta(llave))
            throw new Exception("La sesión no existe.");

        administradorSesion.CerrarSesion(llave);
    }

    public bool LaLlaveEsCorrecta(string llave)
    {
        return administradorSesion.ExisteSesion(llave);
    }

    public Usuario ElUsuarioEstaValidado(string llave)
    {
        var usuario = administradorSesion.ObtenerUsuario(llave);
        if (usuario == null)
            throw new Exception("La sesión no existe.");

        return usuario;
    }
}
