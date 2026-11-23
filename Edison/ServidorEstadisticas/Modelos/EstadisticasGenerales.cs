namespace ServidorEstadisticas.Modelos;

public class EstadisticasGenerales
{
    public int CantidadTotalVentas { get; set; }
    public decimal FacturacionGeneral { get; set; }
    public List<EstadisticaModelo> RankingModelos { get; set; } = new();
}
