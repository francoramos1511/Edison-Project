using Dominio.Administradores;
using Dominio.Excepciones;
using Dominio.Modelos;

namespace Dominio.Servicios;

public class LogicaReserva(AdministradorDeReservas administradorDeReservas, AdministradorDeModelos administradorDeModelos, LogicaHistorial logicaHistorial, object lockModelosYReservas)
{
    private readonly object _lockDecision = lockModelosYReservas;
    private int tiempoDeEspera = 5;

    public Reserva SolicitarReserva(Usuario usuarioQueReservo, string nombreModelo)
    {
        Reserva reserva;
        Modelo modeloAReservar;

        lock (_lockDecision)
        {
            modeloAReservar = administradorDeModelos.ObtenerModelo(nombreModelo)
                               ?? throw new ModeloNoEncontradoException("Modelo no encontrado.");

            reserva = new Reserva
            {
                UsuarioQueReservo = usuarioQueReservo,
                ModeloReservado = modeloAReservar,
                FechaCreacion = DateTime.Now,
                FechaUltimaActualizacion = DateTime.Now,
                Estado = EstadoReserva.Pendiente
            };
            reserva = administradorDeReservas.AgregarReserva(reserva);
        }
        logicaHistorial.RegistrarAccion(usuarioQueReservo, TipoDeAccion.ReservaSolicitada, modeloAReservar.Nombre);

        Thread.Sleep(tiempoDeEspera * 1000);

        lock (_lockDecision)
        {
            // Durante la espera la reserva pudo haber sido cancelada por el usuario o rechazada
            // por el dueño del modelo: en ese caso esa decisión se respeta.
            if (reserva.Estado == EstadoReserva.Pendiente)
            {
                // Solo las reservas confirmadas ocupan stock: las pendientes todavía no fueron decididas.
                List<Reserva> reservasConfirmadas = administradorDeReservas
                    .ObtenerReservasDeModelo(modeloAReservar.Nombre)
                    .FindAll(r => r.Estado == EstadoReserva.Confirmada);
                reserva.Estado = modeloAReservar.StockInicial <= reservasConfirmadas.Count
                    ? EstadoReserva.Rechazada
                    : EstadoReserva.Confirmada;
                reserva.FechaUltimaActualizacion = DateTime.Now;
                reserva = administradorDeReservas.ModificarReserva(reserva);

                List<Reserva> reservasActivas = administradorDeReservas.ObtenerReservasActivasDeModelo(modeloAReservar.Nombre);
                modeloAReservar.disponible = modeloAReservar.StockInicial > reservasActivas.Count;
            }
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

    public Reserva CancelarReserva(Usuario solicitante, int idReserva)
    {
        Reserva? reserva;
        lock (_lockDecision)
        {
            reserva = administradorDeReservas.ObtenerReserva(idReserva);
            if (reserva == null)
                throw new OperacionInvalidaException("No se ha encontrado la reserva.");
            if (reserva.UsuarioQueReservo.Nombre != solicitante.Nombre)
                throw new NoAutorizadoException("Solo el usuario que hizo la reserva puede cancelarla.");
            if (reserva.Estado == EstadoReserva.Rechazada)
                throw new OperacionInvalidaException("La reserva fue rechazada, no es posible cancelarla.");
            if (reserva.Estado == EstadoReserva.Cancelada)
                throw new OperacionInvalidaException("La reserva ya fue cancelada.");

            reserva.Estado = EstadoReserva.Cancelada;
            reserva.FechaUltimaActualizacion = DateTime.Now;
            reserva = administradorDeReservas.ModificarReserva(reserva);

            List<Reserva> reservasActivas = administradorDeReservas.ObtenerReservasActivasDeModelo(reserva.ModeloReservado.Nombre);
            reserva.ModeloReservado.disponible = reserva.ModeloReservado.StockInicial > reservasActivas.Count;
        }

        logicaHistorial.RegistrarAccion(reserva.UsuarioQueReservo, TipoDeAccion.ReservaCancelada, reserva.ModeloReservado.Nombre);

        return reserva;
    }
   
    public Reserva RechazarReserva(Usuario solicitante, int idReserva)
    {
        Reserva? reserva;
        lock (_lockDecision)
        {
            reserva = administradorDeReservas.ObtenerReserva(idReserva);
            if (reserva == null)
                throw new OperacionInvalidaException("No se ha encontrado la reserva.");
            if (reserva.ModeloReservado.UsuarioQueLoCreo.Nombre != solicitante.Nombre)
                throw new NoAutorizadoException("Solo el usuario que subio el modelo puede rechazar la reserva.");
            if (reserva.Estado == EstadoReserva.Rechazada)
                throw new OperacionInvalidaException("La reserva ya fue rechazada.");
            if (reserva.Estado == EstadoReserva.Cancelada)
                throw new OperacionInvalidaException("La reserva fue cancelada, no es posible rechazarla");

            reserva.Estado = EstadoReserva.Rechazada;
            reserva.FechaUltimaActualizacion = DateTime.Now;
            reserva = administradorDeReservas.ModificarReserva(reserva);

            List<Reserva> reservasActivas = administradorDeReservas.ObtenerReservasActivasDeModelo(reserva.ModeloReservado.Nombre);
            reserva.ModeloReservado.disponible = reserva.ModeloReservado.StockInicial > reservasActivas.Count;
        }

        logicaHistorial.RegistrarAccion(reserva.UsuarioQueReservo, TipoDeAccion.ReservaRechazada, reserva.ModeloReservado.Nombre);

        return reserva;
    }
}
