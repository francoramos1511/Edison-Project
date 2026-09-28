using Dominio.Administradores;
using Dominio.Modelos;

namespace Dominio.Servicios;

public class LogicaHistorial(AdministradorDeAccionesDeUsuario administradorDeAccionesDeUsuario)
{
    public AccionDeUsuario RegistrarAccion(Usuario usuario, TipoDeAccion tipo, string? detalle = null)
    {
        var accion = new AccionDeUsuario
        {
            Tipo = tipo,
            Detalle = detalle,
            Fecha = DateTime.Now,
            UsuarioQueRealizoAccion = usuario
        };

        return administradorDeAccionesDeUsuario.AgregarAccion(accion);
    }

    public List<AccionDeUsuario> ObtenerHistorialDeUsuario(Usuario usuario)
    {
        return administradorDeAccionesDeUsuario.ObtenerAccionesDeUsuario(usuario.Nombre);
    }
}
