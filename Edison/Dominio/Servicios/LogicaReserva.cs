using System.Collections.Concurrent;
using Dominio.Administradores;
using Dominio.Excepciones;
using Dominio.Modelos;

namespace Dominio.Servicios;

public class LogicaReserva(AdministradorDeReservas administradorDeReservas, AdministradorDeModelos administradorDeModelos, LogicaHistorial logicaHistorial, object lockModelosYReservas)
{
    private readonly object _lockDecision = lockModelosYReservas;
    private int tiempoDeEspera = 5;
    private string carpetaComprobantes = "Comprobantes";
    private readonly ConcurrentDictionary<int, CancellationTokenSource> cancelacionesDeReservasPendientes = new();

    public event Action<Reserva, EstadoReserva>? EstadoReservaCambiado;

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
        EstadoReservaCambiado?.Invoke(reserva, EstadoReserva.Pendiente);

        ProcesarEnSegundoPlano(reserva);
        return reserva;
    }

    public void ProcesarEnSegundoPlano(Reserva reserva)
    {
        CancellationTokenSource cancelacion = new CancellationTokenSource();
        cancelacionesDeReservasPendientes.TryAdd(reserva.Id, cancelacion);
        _ = DecidirReservaAsync(reserva, cancelacion.Token);
    }

    private async Task DecidirReservaAsync(Reserva reserva, CancellationToken token)
    {
        try
        {
            await Task.Delay(tiempoDeEspera * 1000, token);

            Modelo modelo = reserva.ModeloReservado;
            EstadoReserva estadoFinal;
            lock (_lockDecision)
            {
                if (reserva.Estado != EstadoReserva.Pendiente)
                    return;

                List<Reserva> reservasConfirmadas = administradorDeReservas
                    .ObtenerReservasDeModelo(modelo.Nombre)
                    .FindAll(r => r.Estado == EstadoReserva.Confirmada);
                reserva.Estado = modelo.StockInicial <= reservasConfirmadas.Count
                    ? EstadoReserva.Rechazada
                    : EstadoReserva.Confirmada;
                reserva.FechaUltimaActualizacion = DateTime.Now;
                administradorDeReservas.ModificarReserva(reserva);
                estadoFinal = reserva.Estado;

                List<Reserva> reservasActivas = administradorDeReservas.ObtenerReservasActivasDeModelo(modelo.Nombre);
                modelo.disponible = modelo.StockInicial > reservasActivas.Count;
            }

            if (estadoFinal == EstadoReserva.Confirmada)
                logicaHistorial.RegistrarAccion(reserva.UsuarioQueReservo, TipoDeAccion.CompraRealizada, modelo.Nombre);
            EstadoReservaCambiado?.Invoke(reserva, estadoFinal);

            if (estadoFinal == EstadoReserva.Confirmada)
                await GenerarComprobanteAsync(reserva);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception e)
        {
            Console.WriteLine($"No se pudo resolver la reserva #{reserva.Id}: {e.Message}");
        }
        finally
        {
            if (cancelacionesDeReservasPendientes.TryRemove(reserva.Id, out CancellationTokenSource? cancelacion))
                cancelacion.Dispose();
        }
    }

    public List<Reserva> ConsultarReservasDeUsuario(Usuario usuario)
    {
        return administradorDeReservas.ObtenerReservasDeUsuario(usuario.Nombre);
    }

    public void ConfigurarTiempoDeEspera(int nuevoTiempoDeEspera)
    {
        tiempoDeEspera = nuevoTiempoDeEspera;
    }

    public void ConfigurarCarpetaComprobantes(string nuevaCarpeta)
    {
        carpetaComprobantes = nuevaCarpeta;
    }

    private async Task GenerarComprobanteAsync(Reserva reserva)
    {
        try
        {
            Directory.CreateDirectory(carpetaComprobantes);
            string ruta = Path.Combine(carpetaComprobantes, $"Comprobante_Reserva_{reserva.Id}.txt");
            string contenido = $"""
                                COMPROBANTE DE RESERVA
                                Reserva #{reserva.Id}
                                Usuario: {reserva.UsuarioQueReservo.Nombre}
                                Modelo: {reserva.ModeloReservado.Nombre}
                                Precio: {reserva.ModeloReservado.Precio}
                                Fecha de entrega prometida: {reserva.ModeloReservado.FechaDeEntregaPrometida:yyyy-MM-dd}
                                Fecha de solicitud: {reserva.FechaCreacion:yyyy-MM-dd HH:mm:ss}
                                Fecha de confirmación: {reserva.FechaUltimaActualizacion:yyyy-MM-dd HH:mm:ss}
                                """;
            await File.WriteAllTextAsync(ruta, contenido);
        }
        catch (Exception e)
        {
            Console.WriteLine($"No se pudo generar el comprobante de la reserva #{reserva.Id}: {e.Message}");
        }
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

        CancelarEsperaDeReserva(reserva.Id);
        logicaHistorial.RegistrarAccion(reserva.UsuarioQueReservo, TipoDeAccion.ReservaCancelada, reserva.ModeloReservado.Nombre);
        EstadoReservaCambiado?.Invoke(reserva, EstadoReserva.Cancelada);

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

        CancelarEsperaDeReserva(reserva.Id);
        logicaHistorial.RegistrarAccion(reserva.UsuarioQueReservo, TipoDeAccion.ReservaRechazada, reserva.ModeloReservado.Nombre);
        EstadoReservaCambiado?.Invoke(reserva, EstadoReserva.Rechazada);

        return reserva;
    }

    private void CancelarEsperaDeReserva(int idReserva)
    {
        if (cancelacionesDeReservasPendientes.TryRemove(idReserva, out CancellationTokenSource? cancelacion))
        {
            cancelacion.Cancel();
            cancelacion.Dispose();
        }
    }
}
