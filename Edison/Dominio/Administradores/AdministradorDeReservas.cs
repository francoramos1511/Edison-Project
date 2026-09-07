using Dominio.Modelos;

namespace Dominio.Administradores;

public class AdministradorDeReservas
{
    private readonly List<Reserva> _reservas = new();
    private readonly object _lock = new();

    public Reserva AgregarReserva(Reserva reserva)
    {
        lock (_lock)
        {
            int idPrevia = _reservas.Count <= 0 ? 0 : _reservas.Max(r => r.Id);
            reserva.Id = ++idPrevia;
            _reservas.Add(reserva);
        }

        return reserva;
    }

    public Reserva? BorrarReserva(int id)
    {
        lock (_lock)
        {
            var reserva = _reservas.FirstOrDefault(r => r.Id == id);
            if (reserva == null) return null;

            _reservas.Remove(reserva);
            return reserva;
        }
    }

    public Reserva ModificarReserva(Reserva reserva)
    {
        lock (_lock)
        {
            var index = _reservas.FindIndex(r => r.Id == reserva.Id);
            if (index == -1) throw new Exception("Reserva no encontrado.");

            _reservas[index] = reserva;
        }

        return reserva;
    }

    public List<Reserva> ObtenerTodasLasReservas()
    {
        lock (_lock)
        {
            return new List<Reserva>(_reservas);
        }
    }

    public Reserva? ObtenerReserva(int id)
    {
        lock (_lock)
        {
            return _reservas.FirstOrDefault(r => r.Id == id);
        }
    }

    public List<Reserva> ObtenerReservasDeModelo(string nombreDeModelo)
    {
        lock (_lock)
        {
            return _reservas.FindAll(r => r.ModeloReservado.Nombre == nombreDeModelo);
        }
    }

    public List<Reserva> ObtenerReservasActivasDeModelo(string nombreDeModelo)
    {
        lock (_lock)
        {
            return _reservas.FindAll(r => r.ModeloReservado.Nombre == nombreDeModelo
                                          && (r.Estado == EstadoReserva.Pendiente || r.Estado == EstadoReserva.Confirmada));
        }
    }

    public List<Reserva> ObtenerReservasDeUsuario(string nombreDeUsuario)
    {
        lock (_lock)
        {
            return _reservas.FindAll(r => r.UsuarioQueReservo.Nombre == nombreDeUsuario);
        }
    }
}