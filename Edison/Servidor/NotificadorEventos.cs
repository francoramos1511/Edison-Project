using Common.Eventos;
using Dominio.Modelos;
using Dominio.Servicios;

namespace Servidor;

public class NotificadorEventos
{
    private readonly PublicadorEventos publicador;
    private readonly LogicaModelo logicaModelo;
    private readonly NotificadorCatalogo notificadorCatalogo;

    public NotificadorEventos(PublicadorEventos publicador, LogicaReserva logicaReserva, LogicaModelo logicaModelo,
        NotificadorCatalogo notificadorCatalogo)

    {
        this.publicador = publicador;
        this.logicaModelo = logicaModelo;
        this.notificadorCatalogo = notificadorCatalogo;

        logicaReserva.EstadoReservaCambiado += (reserva, estado) => _ = NotificarReservaAsync(reserva, estado);
        logicaModelo.ModeloCambiado += (modelo, eliminado) => _ = NotificarModeloAsync(modelo, eliminado);
    }

    private async Task NotificarReservaAsync(Reserva reserva, EstadoReserva estado)
    {
        string usuario = reserva.UsuarioQueReservo.Nombre;
        string modelo = reserva.ModeloReservado.Nombre;

        switch (estado)
        {
            case EstadoReserva.Confirmada:
                await PublicarAsync(RutasEventos.ReservaConfirmada,
                    new ReservaConfirmada(reserva.Id, usuario, modelo, reserva.PrecioReservado));
                break;
            case EstadoReserva.Cancelada:
                await PublicarAsync(RutasEventos.ReservaCancelada,
                    new ReservaCancelada(reserva.Id, usuario, modelo));
                break;
            case EstadoReserva.Rechazada:
                await PublicarAsync(RutasEventos.ReservaRechazada,
                    new ReservaRechazada(reserva.Id, usuario, modelo));
                break;
            case EstadoReserva.Vendida:
                await PublicarAsync(RutasEventos.VentaRegistrada,
                    new VentaRegistrada(reserva.Id, reserva.IdPago ?? 0, usuario, modelo, reserva.PrecioReservado));
                break;
        }

        await NotificarVehiculoAsync(modelo);
    }

    private async Task NotificarModeloAsync(Modelo modelo, bool eliminado)
    {
        if (eliminado)
        {
            await PublicarAsync(RutasEventos.VehiculoModificado,
                new VehiculoModificado(modelo.Nombre, modelo.Precio, modelo.StockInicial, 0, true));
            return;
        }

        await NotificarVehiculoAsync(modelo.Nombre);
    }

    private async Task NotificarVehiculoAsync(string nombreModelo)
    {
        DetalleModelo detalle;
        try
        {
            detalle = await logicaModelo.ConsultarModelo(nombreModelo);
        }
        catch (Exception e)
        {
            Console.WriteLine($"No se pudo consultar el modelo {nombreModelo} para notificar el cambio: {e.Message}");
            return;
        }

        await PublicarAsync(RutasEventos.VehiculoModificado,
            new VehiculoModificado(detalle.Modelo.Nombre, detalle.Modelo.Precio, detalle.Modelo.StockInicial,
                detalle.UnidadesDisponibles, false));
    }

    private async Task PublicarAsync(string routingKey, EventoBase evento)
    {
        if (evento is VehiculoModificado vehiculo)
            await notificadorCatalogo.PublicarAsync(vehiculo);

        try
        {
            await publicador.PublicarAsync(routingKey, evento);
        }
        catch (Exception e)
        {
            Console.WriteLine($"No se pudo publicar el evento {routingKey} ({evento.EventoId}): {e.Message}");
        }
    }
}