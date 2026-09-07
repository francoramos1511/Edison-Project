using Dominio.Administradores;
using Dominio.Modelos;

namespace Dominio.Servicios;

public class LogicaReserva(AdministradorDeReservas administradorDeReservas, LogicaHistorial logicaHistorial)
{
    private readonly object _lockDecision = new();
    private int tiempoDeEspera = 5;

    public Reserva SolicitarReserva(Usuario usuarioQueReservo, Modelo modeloAReservar)
    {
        Reserva reserva = new Reserva
        {
            UsuarioQueReservo = usuarioQueReservo,
            ModeloReservado = modeloAReservar,
            FechaCreacion = DateTime.Now,
            FechaUltimaActualizacion = DateTime.Now,
            Estado = EstadoReserva.Pendiente
        };
        reserva = administradorDeReservas.AgregarReserva(reserva);
        logicaHistorial.RegistrarAccion(usuarioQueReservo, TipoDeAccion.ReservaSolicitada, modeloAReservar.Nombre);

        Thread.Sleep(tiempoDeEspera * 1000);

        lock (_lockDecision)
        {
            List<Reserva> reservasActivas = administradorDeReservas.ObtenerReservasActivasDeModelo(modeloAReservar.Nombre);
            reserva.Estado = modeloAReservar.StockInicial <= reservasActivas.Count
                ? EstadoReserva.Rechazada
                : EstadoReserva.Confirmada;
            reserva.FechaUltimaActualizacion = DateTime.Now;
            reserva = administradorDeReservas.ModificarReserva(reserva);

            reservasActivas = administradorDeReservas.ObtenerReservasActivasDeModelo(modeloAReservar.Nombre);
            modeloAReservar.disponible = modeloAReservar.StockInicial > reservasActivas.Count;
        }

        if (reserva.Estado == EstadoReserva.Confirmada)
            logicaHistorial.RegistrarAccion(usuarioQueReservo, TipoDeAccion.CompraRealizada, modeloAReservar.Nombre);

        return reserva;
    }

    public List<Reserva> ConsultarReservasDeUsuario(Usuario usuario)
    {
        return administradorDeReservas.ObtenerReservasDeUsuario(usuario.Nombre);
    }

    public void ConfigurarTiempoDeEspera(int nuevoTiempoDeEspera)
    {
        tiempoDeEspera = nuevoTiempoDeEspera;
    }

    public Reserva CancelarReserva(int idReserva)
    {
        Reserva? reserva = administradorDeReservas.ObtenerReserva(idReserva);
        if (reserva == null)
            throw new Exception("No se ha encontrado la reserva.");
        if (reserva.Estado == EstadoReserva.Rechazada)
            throw new Exception("La reserva fue rechazada, no es posible cancelarla.");
        if (reserva.Estado == EstadoReserva.Cancelada)
            throw new Exception("La reserva ya fue cancelada.");

        lock (_lockDecision)
        {
            reserva.Estado = EstadoReserva.Cancelada;
            reserva.FechaUltimaActualizacion = DateTime.Now;
            reserva = administradorDeReservas.ModificarReserva(reserva);

            List<Reserva> reservasActivas = administradorDeReservas.ObtenerReservasActivasDeModelo(reserva.ModeloReservado.Nombre);
            reserva.ModeloReservado.disponible = reserva.ModeloReservado.StockInicial > reservasActivas.Count;
        }

        logicaHistorial.RegistrarAccion(reserva.UsuarioQueReservo, TipoDeAccion.ReservaCancelada, reserva.ModeloReservado.Nombre);

        return reserva;
    }
}
