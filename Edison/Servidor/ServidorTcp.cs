using System.Net;
using System.Net.Sockets;
using System.Text;
using Common;
using Dominio.Excepciones;
using Dominio.Modelos;
using Dominio.Servicios;

namespace Servidor;

// El servidor TCP de los obligatorios anteriores, ahora corriendo dentro del host web.
// Cuando el host se apaga (Ctrl+C, docker stop) se cancela stoppingToken: se deja de aceptar
// clientes, se desconecta a los activos y se espera a que terminen sus tareas.
public class ServidorTcp(IConfiguration configuracion, AccionesMenu accionesMenu, LogicaSesion logicaSesion,
    LogicaReserva logicaReserva) : BackgroundService
{
    private readonly object lockHilosClientes = new();
    private readonly object lockClientesActivos = new();
    private readonly List<NetworkDataHelper> clientesActivos = new();
    private readonly List<Task> tareasClientes = new();
    private int clientesConectados = 0;
    private int siguienteIdCliente = 0;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        IPAddress ipServidor = IPAddress.Parse(configuracion.LeerObligatoria(ServidorConfig.ClaveIpServidor));
        int puertoServidor = int.Parse(configuracion.LeerObligatoria(ServidorConfig.ClavePuertoServidor));

        await logicaReserva.ReanudarReservasPendientes();

        TcpListener listener = new TcpListener(ipServidor, puertoServidor);
        listener.Start(6);
        Console.WriteLine($"Servidor TCP escuchando en {ipServidor}:{puertoServidor}. Esperando a que se conecten clientes...");
        Console.WriteLine("Presione Ctrl+C para cerrar el servidor de forma controlada (se desconectarán todos los clientes).");

        using (stoppingToken.Register(listener.Stop))
            await AceptarClientesAsync(listener);

        Console.WriteLine("El servidor dejó de aceptar nuevas conexiones.");
        Console.WriteLine("Cerrando conexiones activas...");
        DesconectarClientesActivos();

        Task[] pendientes;
        lock (lockHilosClientes)
            pendientes = tareasClientes.ToArray();
        await Task.WhenAll(pendientes);

        Console.WriteLine("Servidor TCP apagado.");
    }

    private void DesconectarClientesActivos()
    {
        List<NetworkDataHelper> clientes;
        lock (lockClientesActivos)
            clientes = new List<NetworkDataHelper>(clientesActivos);

        foreach (NetworkDataHelper ndh in clientes)
        {
            try
            {
                ndh.Desconectar();
            }
            catch (Exception e) when (e is SocketException or IOException or ObjectDisposedException)
            {
            }
        }
    }

    private async Task AceptarClientesAsync(TcpListener listener)
    {
        while (true)
        {
            TcpClient clienteTcp;
            try
            {
                clienteTcp = await listener.AcceptTcpClientAsync();
            }
            catch (Exception e) when (e is SocketException or ObjectDisposedException)
            {
                return;
            }

            int clienteId;
            lock (lockHilosClientes)
            {
                clientesConectados++;
                clienteId = ++siguienteIdCliente;
                tareasClientes.RemoveAll(t => t.IsCompleted);
                tareasClientes.Add(ManejarClienteAsync(clienteTcp, clienteId));
            }
        }
    }

    private async Task ManejarClienteAsync(TcpClient clienteTcp, int clienteId)
    {
        Console.WriteLine($"Se conectó el cliente {clienteId}, yaay");
        NetworkDataHelper ndh = new NetworkDataHelper(clienteTcp);

        lock (lockClientesActivos)
            clientesActivos.Add(ndh);

        bool clienteConectado = true;

        do
        {
            try
            {
                byte[] bufferComando = await ndh.RecibirMensajeAsync(Protocolo.LargoComando);
                string comandoString = Encoding.UTF8.GetString(bufferComando);
                Comando comando = (Comando)int.Parse(comandoString);

                byte[] bufferLargoDatosComando = await ndh.RecibirMensajeAsync(sizeof(int));
                int largoDatosComando = BitConverter.ToInt32(bufferLargoDatosComando);
                byte[] datosComando = await ndh.RecibirMensajeAsync(largoDatosComando);

                switch (comando)
                {
                    case Comando.Registrar:
                        await accionesMenu.RegistrarAsync(ndh, datosComando);
                        break;
                    case Comando.IniciarSesion:
                        await accionesMenu.IniciarSesionAsync(ndh, datosComando);
                        break;
                    case Comando.CargarDatosDePrueba:
                        await accionesMenu.CargarDatosDePruebaAsync(ndh);
                        break;
                    default:
                        await DespacharComandoAutenticadoAsync(ndh, comando, datosComando);
                        break;
                }
            }
            catch (Exception e) when (e is SocketException or IOException or ObjectDisposedException)
            {
                clienteConectado = false;
            }
            catch (Exception)
            {
                Console.WriteLine($"El cliente #{clienteId} envió datos malformados");
                clienteConectado = false;
            }
        } while (clienteConectado);

        Console.WriteLine($"El cliente {clienteId} dijo chauchas");

        lock (lockClientesActivos)
            clientesActivos.Remove(ndh);

        try
        {
            ndh.Desconectar();
        }
        catch (Exception e) when (e is SocketException or IOException or ObjectDisposedException)
        {
        }

        lock (lockHilosClientes)
        {
            clientesConectados--;
        }
    }

    private async Task DespacharComandoAutenticadoAsync(NetworkDataHelper ndh, Comando comando, byte[] datosComando)
    {
        if (datosComando.Length < sizeof(int))
        {
            await ndh.EnviarRespuestaAsync(CodigoResultado.SesionInvalida);
            return;
        }

        int idSesion = BitConverter.ToInt32(datosComando, 0);
        byte[] datosSinSesion = datosComando[sizeof(int)..];

        Usuario usuario;
        try
        {
            usuario = await logicaSesion.ElUsuarioEstaValidadoAsync(idSesion);
        }
        catch (SesionInvalidaException)
        {
            await ndh.EnviarRespuestaAsync(CodigoResultado.SesionInvalida);
            return;
        }

        switch (comando)
        {
            case Comando.CerrarSesion:
                await accionesMenu.CerrarSesionAsync(ndh, idSesion);
                break;
            case Comando.AltaDeModelo:
                await accionesMenu.AltaDeModeloAsync(ndh, usuario, datosSinSesion);
                break;
            case Comando.ModificarModelo:
                await accionesMenu.ModificarModeloAsync(ndh, usuario, datosSinSesion);
                break;
            case Comando.BajaDeModelo:
                await accionesMenu.BajaDeModeloAsync(ndh, usuario, datosSinSesion);
                break;
            case Comando.GenerarReserva:
                await accionesMenu.GenerarReservaAsync(ndh, usuario, datosSinSesion);
                break;
            case Comando.CancelarReserva:
                await accionesMenu.CancelarReservaAsync(ndh, usuario, datosSinSesion);
                break;
            case Comando.RechazarReserva:
                await accionesMenu.RechazarReservaAsync(ndh, usuario, datosSinSesion);
                break;
            case Comando.VerReservas:
                await accionesMenu.VerReservasAsync(ndh, usuario, datosSinSesion);
                break;
            case Comando.BuscarVehiculo:
                await accionesMenu.BuscarVehiculoAsync(ndh, usuario, datosSinSesion);
                break;
            case Comando.ConsultarVehiculo:
                await accionesMenu.ConsultarVehiculoAsync(ndh, usuario, datosSinSesion);
                break;
            case Comando.DescargarImagen:
                await accionesMenu.DescargarImagenAsync(ndh, usuario, datosSinSesion);
                break;
            case Comando.Historial:
                await accionesMenu.HistorialAsync(ndh, usuario, datosSinSesion);
                break;
            default:
                await ndh.EnviarRespuestaAsync(CodigoResultado.OperacionInvalida);
                break;
        }
    }
}
