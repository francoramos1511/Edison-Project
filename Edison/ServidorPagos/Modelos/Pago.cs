using System.Text.Json.Serialization;

namespace ServidorPagos.Modelos;

public class Pago
{
    public int Id { get; set; }
    public int IdReserva { get; set; }
    public decimal Monto { get; set; }
    public EstadoPago Estado { get; set; }
    public DateTime Fecha { get; set; }
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum EstadoPago
{
    Pendiente,
    Acreditado,
    Rechazado
}