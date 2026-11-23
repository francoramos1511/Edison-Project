namespace ServidorEstadisticas.Modelos;

public class EstadisticaModelo
{
    public string Modelo { get; set; } = string.Empty;
    public int CantidadReservasConfirmadas { get; set; }
    public int CantidadVentasAcreditadas { get; set; }
    public decimal TotalFacturado { get; set; }
}
