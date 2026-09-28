using Dominio.Modelos;

namespace Dominio.Administradores;

public class AdministradorDeUsuarios
{
    private readonly List<Usuario> _usuarios = new();
    private readonly object _lock = new();

    public Usuario AgregarUsuario(Usuario usuario)
    {
        lock (_lock)
        {
            _usuarios.Add(usuario);
        }
        return usuario;
    }

    public Usuario? BorrarUsuario(string nombreDeUsuario)
    {
        lock (_lock)
        {
            var usuario = _usuarios.FirstOrDefault(u => u.Nombre == nombreDeUsuario);
            if (usuario == null) return null;

            _usuarios.Remove(usuario);
            return usuario;
        }
    }

    public Usuario ModificarUsuario(Usuario usuario)
    {
        lock (_lock)
        {
            var index = _usuarios.FindIndex(u => u.Nombre == usuario.Nombre);
            if (index == -1) throw new Exception("Usuario no encontrado.");

            _usuarios[index] = usuario;
        }
        return usuario;
    }

    public List<Usuario> ObtenerTodosLosUsuarios()
    {
        lock (_lock)
        {
            return new List<Usuario>(_usuarios);
        }
    }

    public Usuario? ObtenerUsuario(string nombreDeUsuario)
    {
        lock (_lock)
        {
            return _usuarios.FirstOrDefault(u => u.Nombre == nombreDeUsuario);
        }
    }
}