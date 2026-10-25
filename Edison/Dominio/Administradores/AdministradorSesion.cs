using Common;
using Dominio.Database;
using Dominio.Modelos;
using MySqlConnector;

namespace Dominio.Administradores;

public class AdministradorSesion
{
    private readonly string connectionString;
    
    private readonly List<Sesion> _sesiones = new();
    private readonly object _lock = new();
    private int _siguienteId = 1;

    public AdministradorSesion(SettingsManager settings)
    {
        MySqlConnectionStringBuilder builder = new MySqlConnectionStringBuilder
        {
            Server = settings.LeerConfig(BaseDeDatosConfig.ClaveHost),
            Port = uint.Parse(settings.LeerConfig(BaseDeDatosConfig.ClavePuerto)),
            Database = settings.LeerConfig(BaseDeDatosConfig.ClaveNombre),
            UserID = settings.LeerConfig(BaseDeDatosConfig.ClaveUsuario),
            Password = settings.LeerConfig(BaseDeDatosConfig.ClaveContrasena),
        };
        connectionString = builder.ConnectionString;
    }
    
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