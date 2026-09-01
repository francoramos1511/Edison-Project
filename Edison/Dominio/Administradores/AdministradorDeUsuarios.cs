using Dominio.Modelos;

namespace Dominio.Administradores;

public class AdministradorDeUsuarios(ContextoDb context)
{
    public Usuario AgregarUsuario(Usuario usuario)
    {
        context.Usuarios.Add(usuario);
        context.SaveChanges();
        return usuario;
    }

    public Usuario BorrarUsuario(string nombreDeUsuario)
    {
        var user = context.Usuarios.Find(nombreDeUsuario);
        if (user == null) return user;
        
        context.Usuarios.Remove(user);
        context.SaveChanges();

        return user;
    }

    public Usuario ModificarUsuario(Usuario usuario)
    {
        context.Usuarios.Update(usuario);
        context.SaveChanges();
        return usuario;
    }

    public List<Usuario> ObtenerTodosLosUsuarios()
    {
        return context.Usuarios.ToList();
    }

    public Usuario ObtenerUsuario(string nombreDeUsuario)
    {
        return context.Usuarios.Find(nombreDeUsuario);
    }
}