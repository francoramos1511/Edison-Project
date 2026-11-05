namespace ServidorComprobantes.Modelos;

public class ComprobanteVenta
{
    public int IdReserva { get; set; }
    public int IdPago { get; set; }
    public string Usuario { get; set; } = string.Empty;
    public string Modelo { get; set; } = string.Empty;
    public decimal Importe { get; set; }
    public DateTime Fecha { get; set; }
}
