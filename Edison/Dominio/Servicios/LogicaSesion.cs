using Dominio.Administradores;
using Dominio.Excepciones;
using Dominio.Modelos;

namespace Dominio.Servicios;

public class LogicaSesion(AdministradorSesion administradorSesion, LogicaUsuario logicaUsuario, LogicaHistorial logicaHistorial)
{
    public Sesion IniciarSesion(Usuario usuario)
    {
        Usuario usuarioValidado = logicaUsuario.ElUsuarioEsValido(usuario);
        Sesion sesion = administradorSesion.IniciarSesion(usuarioValidado);
        
        logicaHistorial.RegistrarAccion(usuarioValidado, TipoDeAccion.InicioDeSesion);
        return sesion;
    }

    public void CerrarSesion(int id)
    {
        if (!LaIdEsCorrecta(id))
            throw new SesionInvalidaException("La sesión no existe.");

        Usuario usuario = ElUsuarioEstaValidado(id);
        administradorSesion.CerrarSesion(id);

        logicaHistorial.RegistrarAccion(usuario, TipoDeAccion.CierreDeSesion);
    }

    public bool LaIdEsCorrecta(int id)
    {
        return administradorSesion.ExisteSesion(id);
    }

    public Usuario ElUsuarioEstaValidado(int id)
    {
        var usuario = administradorSesion.ObtenerUsuario(id);
        if (usuario == null)
            throw new SesionInvalidaException("La sesión no existe.");

        return usuario;
    }
}
