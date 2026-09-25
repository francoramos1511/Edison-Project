using Dominio.Modelos;

namespace Dominio.Administradores;

public class AdministradorSesion
{
    private readonly List<Sesion> _sesiones = new();
    private readonly object _lock = new();
    private int _siguienteId = 1;

    public Sesion IniciarSesion(Usuario usuario)
    {
        lock (_lock)
        {
            Sesion? sesionExistente = UsuarioYaInicioSesion(usuario);
            if (sesionExistente != null)
                return sesionExistente;

            Sesion sesion = new Sesion
            {
                Id = _siguienteId++,
                UsuarioQueInicioSesion = usuario
            };
            _sesiones.Add(sesion);
            return sesion;
        }
    }

    public void CerrarSesion(int id)
    {
        lock (_lock)
        {
            var sesion = _sesiones.FirstOrDefault(s => s.Id == id);
            if (sesion != null)
                _sesiones.Remove(sesion);
        }
    }

    public bool ExisteSesion(int id)
    {
        lock (_lock)
        {
            return _sesiones.Any(s => s.Id == id);
        }
    }

    public Sesion? UsuarioYaInicioSesion(Usuario usuario)
    {
        lock (_lock)
        {
            return _sesiones.FirstOrDefault(s => s.UsuarioQueInicioSesion == usuario);
        }
    }

    public Usuario? ObtenerUsuario(int id)
    {
        lock (_lock)
        {
            return _sesiones.FirstOrDefault(s => s.Id == id)?.UsuarioQueInicioSesion;
        }
    }
}