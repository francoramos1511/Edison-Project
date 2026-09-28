using Dominio.Modelos;

namespace Dominio.Administradores;

public class AdministradorDeAccionesDeUsuario
{
    private readonly List<AccionDeUsuario> _acciones = new();
    private readonly object _lock = new();

    public AccionDeUsuario AgregarAccion(AccionDeUsuario accion)
    {
        lock (_lock)
        {
            int idPrevia = _acciones.Count <= 0 ? 0 : _acciones.Max(a => a.Id);
            accion.Id = ++idPrevia;
            _acciones.Add(accion);
        }

        return accion;
    }

    public List<AccionDeUsuario> ObtenerTodasLasAcciones()
    {
        lock (_lock)
        {
            return new List<AccionDeUsuario>(_acciones);
        }
    }

    public List<AccionDeUsuario> ObtenerAccionesDeUsuario(string nombreDeUsuario)
    {
        lock (_lock)
        {
            return _acciones.FindAll(a => a.UsuarioQueRealizoAccion.Nombre == nombreDeUsuario);
        }
    }
}
