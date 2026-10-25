using Dominio.Administradores;
using Dominio.Excepciones;
using Dominio.Modelos;

namespace Dominio.Servicios;

public class LogicaSesion(AdministradorSesion administradorSesion, LogicaUsuario logicaUsuario, LogicaHistorial logicaHistorial)
{
    public async Task<Sesion> IniciarSesion(Usuario usuario)
    {
        Usuario usuarioValidado = await logicaUsuario.ElUsuarioEsValido(usuario);
        Sesion sesion = await administradorSesion.IniciarSesion(usuarioValidado);
        
        await logicaHistorial.RegistrarAccion(usuarioValidado, TipoDeAccion.InicioDeSesion);
        return sesion;
    }

    public async Task CerrarSesion(int id)
    {
        if (!await LaIdEsCorrectaAsync(id))
            throw new SesionInvalidaException("La sesión no existe.");

        Usuario usuario = await ElUsuarioEstaValidadoAsync(id);
        await administradorSesion.CerrarSesion(id);

        await logicaHistorial.RegistrarAccion(usuario, TipoDeAccion.CierreDeSesion);
    }

    public async Task<bool> LaIdEsCorrectaAsync(int id)
    {
        return await administradorSesion.ExisteSesion(id);
    }

    public async Task<Usuario> ElUsuarioEstaValidadoAsync(int id)
    {
        var usuario = await administradorSesion.ObtenerUsuario(id);
        if (usuario == null)
            throw new SesionInvalidaException("La sesión no existe.");

        return usuario;
    }
}
