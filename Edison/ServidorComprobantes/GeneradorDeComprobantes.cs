using ServidorComprobantes.Modelos;

namespace ServidorComprobantes;

public class GeneradorDeComprobantes
{
    public static string GenerarTexto(ComprobanteVenta comprobante)
    {
        return
            "COMPROBANTE DE VENTA\n" +
            $"Venta #{comprobante.IdPago}\n" +
            $"Reserva asociada: #{comprobante.IdReserva}\n" +
            $"Comprador: {comprobante.Usuario}\n" +
            $"Vehículo: {comprobante.Modelo}\n" +
            $"Importe: {comprobante.Importe:F2}\n" +
            $"Fecha de venta: {comprobante.Fecha:yyyy-MM-dd HH:mm:ss}";
    }
}
