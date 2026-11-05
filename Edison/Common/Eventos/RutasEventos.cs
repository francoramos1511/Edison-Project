namespace Common.Eventos;

// Nombres compartidos entre quien publica y quien consume. Como el exchange es de tipo
// topic, cada consumidor puede suscribirse a una routing key exacta ("reserva.confirmada")
// o a un patrón ("reserva.*" = todos los eventos de reservas).
public static class RutasEventos
{
    public const string Exchange = "edison.eventos";

    public const string ReservaConfirmada = "reserva.confirmada";
    public const string ReservaCancelada = "reserva.cancelada";
    public const string VentaRegistrada = "venta.registrada";
    public const string VehiculoModificado = "vehiculo.modificado";
}
