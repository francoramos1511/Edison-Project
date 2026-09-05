namespace Dominio.Modelos;

public class AccionDeUsuario
{
    public int Id { get; set; }
    public string Accion { get; set; }
    public string? Detalle { get; set; }
    public DateTime Fecha { get; set; }
    public Usuario UsuarioQueRealizoAccion { get; set; }
}