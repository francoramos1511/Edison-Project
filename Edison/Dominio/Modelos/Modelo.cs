namespace Dominio.Modelos;

public class Modelo
{
    public string Nombre { get; set; }
    public Usuario UsuarioQueLoCreo { get; set; }
    public string Descripcion { get; set; }
    public float Precio { get; set; }
    public DateTime FechaDeEntrega { get; set; }
    public int StockInicial { get; set; }
    public string Imagen { get; set; }
    //public Reserva Reservas { get; set; }
}