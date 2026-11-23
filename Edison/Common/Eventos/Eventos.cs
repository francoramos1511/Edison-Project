namespace Common.Eventos;

public record ReservaConfirmada(int IdReserva, string Usuario, string Modelo, decimal Precio) : EventoBase;

public record ReservaCancelada(int IdReserva, string Usuario, string Modelo) : EventoBase;

public record ReservaRechazada(int IdReserva, string Usuario, string Modelo) : EventoBase;

public record VentaRegistrada(int IdReserva, int IdPago, string Usuario, string Modelo, decimal Importe) : EventoBase;

public record VehiculoModificado(string Modelo, decimal Precio, int StockInicial, int UnidadesDisponibles,
    bool Eliminado) : EventoBase;
