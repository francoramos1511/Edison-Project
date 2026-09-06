using Dominio.Administradores;
using Dominio.Modelos;

namespace Dominio.Servicios;

public class LogicaReserva(AdministradorDeReservas administradorDeReservas)
{
    private int tiempoDeEspera = 5;
    
    public Reserva SolicitarReserva(Usuario usuarioQueReservo, Modelo modeloAReservar)
    {
        Reserva reserva = new Reserva();
        reserva.UsuarioQueReservo = usuarioQueReservo;
        reserva.ModeloReservado = modeloAReservar;
        reserva.FechaCreacion = DateTime.Now;
        reserva.Estado = EstadoReserva.Pendiente;
        reserva = administradorDeReservas.AgregarReserva(reserva);
        
        List<Reserva> reservasDelModelo = administradorDeReservas.ObtenerReservasDeModeloNoCanceladas(modeloAReservar.Nombre);
        Thread.Sleep(this.tiempoDeEspera * 1000);
        if(modeloAReservar.StockInicial <= reservasDelModelo.Count)
            reserva.Estado = EstadoReserva.Rechazada;
        else
            reserva.Estado = EstadoReserva.Confirmada;
        
        reservasDelModelo = administradorDeReservas.ObtenerReservasDeModeloNoCanceladas(modeloAReservar.Nombre);
        if (modeloAReservar.StockInicial <= reservasDelModelo.Count)
            modeloAReservar.disponible = false;
        
        return administradorDeReservas.ModificarReserva(reserva);
    }

    public void ConfigurarTiempoDeEspera(int nuevoTiempoDeEspera)
    {
        this.tiempoDeEspera = nuevoTiempoDeEspera;
    }

    public Reserva CancelarReserva(int idReserva)
    {
        Reserva reserva = administradorDeReservas.ObtenerReserva(idReserva);
        if (reserva != null)
                throw new Exception("No se ha encontrado la reserva");
        else if(reserva.Estado == EstadoReserva.Rechazada)
                throw new Exception("La reserva fue rechazada, no es posible cancelarla.");
        else if(reserva.Estado == EstadoReserva.Cancelada)
                throw new Exception("La reserva ya fue cancelada.");
        
        reserva.Estado = EstadoReserva.Cancelada;
        reserva.FechaUltimaActualizacion = DateTime.Now;
        reserva = administradorDeReservas.ModificarReserva(reserva);
        
        return reserva;
    }
}
