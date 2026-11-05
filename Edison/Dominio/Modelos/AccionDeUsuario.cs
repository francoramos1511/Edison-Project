namespace Dominio.Modelos;

public class AccionDeUsuario
{
    public int Id { get; set; }
    public TipoDeAccion Tipo { get; set; }
    public string? Detalle { get; set; }
    public DateTime Fecha { get; set; }
    public Usuario UsuarioQueRealizoAccion { get; set; }
}

public enum TipoDeAccion
{
    InicioDeSesion,
    CierreDeSesion,
    ModeloCreado,
    ModeloModificado,
    ModeloEliminado,
    ReservaSolicitada,
    CompraRealizada,
    ReservaCancelada,
    ReservaRechazada,
    VentaRegistrada
}
