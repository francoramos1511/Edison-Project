namespace Common.Eventos;

public static class RutasEventos
{
    public const string Exchange = "edison.eventos";

    public const string ReservaConfirmada = "reserva.confirmada";
    public const string ReservaCancelada = "reserva.cancelada";
    public const string ReservaRechazada = "reserva.rechazada";
    public const string VentaRegistrada = "venta.registrada";
    public const string VehiculoModificado = "vehiculo.modificado";

    public const string ColaPagos = "pagos";
    public const string ColaEstadisticas = "estadisticas";
    public const string ColaComprobantes = "comprobantes";

    public static readonly IReadOnlyDictionary<string, string[]> SuscripcionesPorCola = new Dictionary<string, string[]>
    {
        [ColaPagos] = [ReservaConfirmada, ReservaCancelada, ReservaRechazada, VehiculoModificado],
        [ColaEstadisticas] = [ReservaConfirmada, VentaRegistrada],
        [ColaComprobantes] = [VentaRegistrada]
    };
}
