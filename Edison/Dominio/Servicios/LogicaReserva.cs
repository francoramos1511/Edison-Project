using Dominio.Administradores;
using Dominio.Modelos;

namespace Dominio.Servicios;

public class LogicaReserva(AdministradorDeReservas administradorDeReservas)
{
    private int tiempoDeEspera = 5;
    
    public Reserva solicitarReserva(Usuario usuarioQueReservo, Modelo modeloAReservar)
    {
        Reserva reserva = new Reserva();
        reserva.UsuarioQueReservo = usuarioQueReservo;
        reserva.ModeloReservado = modeloAReservar;
        reserva.FechaCreacion = DateTime.Now;
        reserva.Estado = EstadoReserva.Pendiente;
        reserva = administradorDeReservas.AgregarReserva(reserva);
        
        List<Reserva> reservasDelModelo = administradorDeReservas.ObtenerReservasDeModeloConfirmadasOPendientes(modeloAReservar.Nombre);
        Thread.Sleep(this.tiempoDeEspera * 1000);
        if(modeloAReservar.StockInicial <= reservasDelModelo.Count)
            reserva.Estado = EstadoReserva.Rechazada;
        else
            reserva.Estado = EstadoReserva.Confirmada;
        
        return administradorDeReservas.ModificarReserva(reserva);
    }

    public void configurarTiempoDeEspera(int nuevoTiempoDeEspera)
    {
        this.tiempoDeEspera = nuevoTiempoDeEspera;
    }
}
