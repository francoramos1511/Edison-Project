using Dominio.Administradores;
using Dominio.Modelos;

namespace Dominio.Servicios;

public class LogicaHistorial(AdministradorDeAccionesDeUsuario administradorDeAccionesDeUsuario)
{
    public async Task<AccionDeUsuario> RegistrarAccion(Usuario usuario, TipoDeAccion tipo, string? detalle = null)
    {
        var accion = new AccionDeUsuario
        {
            Tipo = tipo,
            Detalle = detalle,
            Fecha = DateTime.Now,
            UsuarioQueRealizoAccion = usuario
        };

        return await administradorDeAccionesDeUsuario.AgregarAccion(accion);
    }

    public async Task<List<AccionDeUsuario>> ObtenerHistorialDeUsuario(Usuario usuario)
    {
        return await administradorDeAccionesDeUsuario.ObtenerAccionesDeUsuario(usuario.Nombre);
    }
}
