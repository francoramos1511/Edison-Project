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
            var sesion = new Sesion
            {
                Id = _siguienteId++,
                Llave = Guid.NewGuid().ToString(),
                UsuarioQueInicioSesion = usuario
            };
            _sesiones.Add(sesion);
            return sesion;
        }
    }

    public void CerrarSesion(string llave)
    {
        lock (_lock)
        {
            var sesion = _sesiones.FirstOrDefault(s => s.Llave == llave);
            if (sesion != null)
                _sesiones.Remove(sesion);
        }
    }

    public bool ExisteSesion(string llave)
    {
        lock (_lock)
        {
            return _sesiones.Any(s => s.Llave == llave);
        }
    }

    public Usuario? ObtenerUsuario(string llave)
    {
        lock (_lock)
        {
            return _sesiones.FirstOrDefault(s => s.Llave == llave)?.UsuarioQueInicioSesion;
        }
    }
}
