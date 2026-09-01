namespace Dominio.Modelos;

public class Sesion
{
    public int Id { get; set; }
    public string Llave { get; set; }
    public Usuario UsuarioQueInicioSesion { get; set; }
}