namespace Common.Eventos;

// Los eventos del sistema (SP2). Viajan en JSON por el exchange RutasEventos.Exchange,
// cada uno con su routing key.

// Una reserva pasó a Confirmada. El precio es el que quedó congelado al reservar.
public record ReservaConfirmada(int IdReserva, string Usuario, string Modelo, decimal Precio) : EventoBase;

// Una reserva fue cancelada por el usuario que la hizo.
public record ReservaCancelada(int IdReserva, string Usuario, string Modelo) : EventoBase;

// Se acreditó el pago de una reserva confirmada y se registró la venta.
public record VentaRegistrada(int IdReserva, int IdPago, string Usuario, string Modelo, decimal Importe) : EventoBase;

// Se dio de alta, se modificó o se dio de baja un vehículo (precio o stock cambiaron).
public record VehiculoModificado(string Modelo, decimal Precio, int StockInicial, int UnidadesDisponibles,
    bool Eliminado) : EventoBase;
