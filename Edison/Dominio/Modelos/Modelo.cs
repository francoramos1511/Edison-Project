namespace Dominio.Modelos;

public class Modelo
{
    public string Nombre { get; set; }
    public Usuario UsuarioQueLoCreo { get; set; }
    public string Descripcion { get; set; }
    public decimal Precio { get; set; }
    public DateTime FechaDeEntregaPrometida { get; set; }
    public int StockInicial { get; set; }
    public string? Imagen { get; set; }
    public bool disponible { get; set; } = true;
}