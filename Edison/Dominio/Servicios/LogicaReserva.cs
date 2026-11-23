using System.Collections.Concurrent;
using Dominio.Administradores;
using Dominio.Excepciones;
using Dominio.Modelos;

namespace Dominio.Servicios;

public class LogicaReserva(AdministradorDeReservas administradorDeReservas, AdministradorDeModelos administradorDeModelos, LogicaHistorial logicaHistorial, SemaphoreSlim lockModelosYReservas)
{
    private int tiempoDeEspera = 5;
    private string carpetaComprobantes = "Comprobantes";
    private readonly ConcurrentDictionary<int, CancellationTokenSource> cancelacionesDeReservasPendientes = new();

    public event Action<Reserva, EstadoReserva>? EstadoReservaCambiado;

    public async Task<Reserva> SolicitarReserva(Usuario usuarioQueReservo, string nombreModelo)
    {
        Reserva reserva;
        Modelo modeloAReservar;

        await lockModelosYReservas.WaitAsync();
        try
        {
            modeloAReservar = await administradorDeModelos.ObtenerModelo(nombreModelo)
                               ?? throw new ModeloNoEncontradoException("Modelo no encontrado.");

            reserva = new Reserva
            {
                UsuarioQueReservo = usuarioQueReservo,
                ModeloReservado = modeloAReservar,
                PrecioReservado = modeloAReservar.Precio,
                FechaCreacion = DateTime.Now,
                FechaUltimaActualizacion = DateTime.Now,
                Estado = EstadoReserva.Pendiente
            };
            reserva = await administradorDeReservas.AgregarReserva(reserva);
        }
        finally { lockModelosYReservas.Release(); }
        await logicaHistorial.RegistrarAccion(usuarioQueReservo, TipoDeAccion.ReservaSolicitada, modeloAReservar.Nombre);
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

    public async Task ReanudarReservasPendientes()
    {
        foreach (Reserva reserva in (await administradorDeReservas.ObtenerTodasLasReservas()).FindAll(r => r.Estado == EstadoReserva.Pendiente))
            ProcesarEnSegundoPlano(reserva);
    }

    private async Task DecidirReservaAsync(Reserva reserva, CancellationToken token)
    {
        try
        {
            await Task.Delay(tiempoDeEspera * 1000, token);

            Modelo modelo = reserva.ModeloReservado;
            EstadoReserva estadoFinal;
            await lockModelosYReservas.WaitAsync();
            try
            {
                modelo = reserva.ModeloReservado = (await administradorDeModelos.ObtenerModelo (modelo.Nombre))!;

                List<Reserva> reservasConfirmadas = (await administradorDeReservas
                    .ObtenerReservasDeModelo(modelo.Nombre))
                    .FindAll(r => r.Estado is EstadoReserva.Confirmada or EstadoReserva.Vendida);
                reserva.Estado = modelo.StockInicial <= reservasConfirmadas.Count
                    ? EstadoReserva.Rechazada
                    : EstadoReserva.Confirmada;
                reserva.FechaUltimaActualizacion = DateTime.Now;
                if (!await administradorDeReservas.ModificarReserva(reserva, EstadoReserva.Pendiente))
                    return; 
                estadoFinal = reserva.Estado;

                List<Reserva> reservasActivas = await administradorDeReservas.ObtenerReservasActivasDeModelo(modelo.Nombre);
                modelo.disponible = modelo.StockInicial > reservasActivas.Count;
                await administradorDeModelos.ModificarModelo(modelo);
            }
            finally { lockModelosYReservas.Release(); }

            if (estadoFinal == EstadoReserva.Confirmada)
                await logicaHistorial.RegistrarAccion(reserva.UsuarioQueReservo, TipoDeAccion.CompraRealizada, modelo.Nombre);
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

    public async Task<List<Reserva>> ConsultarReservasDeUsuario(Usuario usuario)
    {
        return await administradorDeReservas.ObtenerReservasDeUsuario(usuario.Nombre);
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
                                Precio: {reserva.PrecioReservado}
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

    public async Task<Reserva> CancelarReserva(Usuario solicitante, int idReserva)
    {
        Reserva? reserva;
        await lockModelosYReservas.WaitAsync();
        try
        {
            reserva = await administradorDeReservas.ObtenerReserva(idReserva);
            if (reserva == null)
                throw new OperacionInvalidaException("No se ha encontrado la reserva.");
            if (reserva.UsuarioQueReservo.Nombre != solicitante.Nombre)
                throw new NoAutorizadoException("Solo el usuario que hizo la reserva puede cancelarla.");
            if (reserva.Estado == EstadoReserva.Rechazada)
                throw new OperacionInvalidaException("La reserva fue rechazada, no es posible cancelarla.");
            if (reserva.Estado == EstadoReserva.Cancelada)
                throw new OperacionInvalidaException("La reserva ya fue cancelada.");
            if (reserva.Estado == EstadoReserva.Vendida)
                throw new OperacionInvalidaException("La reserva ya tiene el pago acreditado, no es posible cancelarla.");

            EstadoReserva estadoAnterior = reserva.Estado;
            reserva.Estado = EstadoReserva.Cancelada;
            reserva.FechaUltimaActualizacion = DateTime.Now;
            if (!await administradorDeReservas.ModificarReserva(reserva, estadoAnterior))
                throw new OperacionInvalidaException("La reserva cambió de estado, intente nuevamente.");

            List<Reserva> reservasActivas = await administradorDeReservas.ObtenerReservasActivasDeModelo(reserva.ModeloReservado.Nombre);
            reserva.ModeloReservado.disponible = reserva.ModeloReservado.StockInicial > reservasActivas.Count;
            await administradorDeModelos.ModificarModelo(reserva.ModeloReservado);
        }
        finally { lockModelosYReservas.Release(); }

        CancelarEsperaDeReserva(reserva.Id);
        await logicaHistorial.RegistrarAccion(reserva.UsuarioQueReservo, TipoDeAccion.ReservaCancelada, reserva.ModeloReservado.Nombre);
        EstadoReservaCambiado?.Invoke(reserva, EstadoReserva.Cancelada);

        return reserva;
    }
   
    public async Task<Reserva> RechazarReserva(Usuario solicitante, int idReserva)
    {
        Reserva? reserva;
        await lockModelosYReservas.WaitAsync();
        try
        {
            reserva = await administradorDeReservas.ObtenerReserva(idReserva);
            if (reserva == null)
                throw new OperacionInvalidaException("No se ha encontrado la reserva.");
            if (reserva.ModeloReservado.UsuarioQueLoCreo.Nombre != solicitante.Nombre)
                throw new NoAutorizadoException("Solo el usuario que subio el modelo puede rechazar la reserva.");
            if (reserva.Estado == EstadoReserva.Rechazada)
                throw new OperacionInvalidaException("La reserva ya fue rechazada.");
            if (reserva.Estado == EstadoReserva.Cancelada)
                throw new OperacionInvalidaException("La reserva fue cancelada, no es posible rechazarla");
            if (reserva.Estado == EstadoReserva.Vendida)
                throw new OperacionInvalidaException("La reserva ya tiene el pago acreditado, no es posible rechazarla.");

            EstadoReserva estadoAnterior = reserva.Estado;
            reserva.Estado = EstadoReserva.Rechazada;
            reserva.FechaUltimaActualizacion = DateTime.Now;
            if (!await administradorDeReservas.ModificarReserva(reserva, estadoAnterior))
                throw new OperacionInvalidaException("La reserva cambió de estado, intente nuevamente.");

            List<Reserva> reservasActivas = await administradorDeReservas.ObtenerReservasActivasDeModelo(reserva.ModeloReservado.Nombre);
            reserva.ModeloReservado.disponible = reserva.ModeloReservado.StockInicial > reservasActivas.Count;
            await administradorDeModelos.ModificarModelo(reserva.ModeloReservado);
        }
        finally { lockModelosYReservas.Release(); }

        CancelarEsperaDeReserva(reserva.Id);
        await logicaHistorial.RegistrarAccion(reserva.UsuarioQueReservo, TipoDeAccion.ReservaRechazada, reserva.ModeloReservado.Nombre);
        EstadoReservaCambiado?.Invoke(reserva, EstadoReserva.Rechazada);

        return reserva;
    }

    public async Task<Reserva> ConvertirEnVenta(int idReserva, int idPago)
    {
        Reserva? reserva;
        await lockModelosYReservas.WaitAsync();
        try
        {
            reserva = await administradorDeReservas.ObtenerReserva(idReserva);
            if (reserva == null)
                throw new OperacionInvalidaException("No se ha encontrado la reserva.");
            if (reserva.Estado == EstadoReserva.Vendida && reserva.IdPago == idPago)
                throw new VentaYaRegistradaException($"El pago #{idPago} ya fue registrado como venta.");
            if (reserva.Estado != EstadoReserva.Confirmada)
                throw new OperacionInvalidaException(
                    $"Solo una reserva confirmada puede pasar a venta (la reserva está {reserva.Estado}).");

            reserva.Estado = EstadoReserva.Vendida;
            reserva.IdPago = idPago;
            reserva.FechaUltimaActualizacion = DateTime.Now;
            if (!await administradorDeReservas.RegistrarVenta(reserva))
                throw new OperacionInvalidaException("La reserva cambió de estado, intente nuevamente.");
        }
        finally { lockModelosYReservas.Release(); }

        await logicaHistorial.RegistrarAccion(reserva.UsuarioQueReservo, TipoDeAccion.VentaRegistrada, reserva.ModeloReservado.Nombre);
        EstadoReservaCambiado?.Invoke(reserva, EstadoReserva.Vendida);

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
