
namespace Dominio.Modelos;

public class Reserva
{
    public int Id { get; set; }
    public Usuario UsuarioQueReservo { get; set; }
    public Modelo ModeloReservado { get; set; }
    public decimal PrecioReservado { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime FechaUltimaActualizacion { get; set; }
    public EstadoReserva Estado { get; set; }
    public int? IdPago { get; set; }
}

public enum EstadoReserva 
{
    Pendiente,
    Confirmada,
    Rechazada,
    Cancelada,
    Vendida
}