using System.Net.Sockets;
using System.Net;
using System.Text;
using Common;
using Dominio.Administradores;
using Dominio.Database;
using Dominio.Excepciones;
using Dominio.Modelos;
using Dominio.Servicios;

namespace Servidor;

class Servidor
{
    private static readonly SettingsManager settingsManager = new SettingsManager();
    private static readonly FabricaDeConexiones fabricaDeConexiones = new FabricaDeConexiones(settingsManager);
    private static readonly AdministradorDeUsuarios administradorDeUsuarios = new AdministradorDeUsuarios(fabricaDeConexiones);
    private static readonly AdministradorDeModelos administradorDeModelos = new AdministradorDeModelos(fabricaDeConexiones);
    private static readonly AdministradorDeReservas administradorDeReservas = new AdministradorDeReservas(fabricaDeConexiones);
    private static readonly SemaphoreSlim lockModelosYReservas = new(1, 1);
    private static readonly LogicaUsuario logicaUsuario = new LogicaUsuario(administradorDeUsuarios);
    private static readonly LogicaHistorial logicaHistorial =
        new LogicaHistorial(new AdministradorDeAccionesDeUsuario(fabricaDeConexiones));
    private static readonly LogicaModelo logicaModelo = new LogicaModelo(administradorDeModelos,
        administradorDeReservas, logicaHistorial, lockModelosYReservas);
    private static readonly LogicaReserva logicaReserva = new LogicaReserva(administradorDeReservas,
        administradorDeModelos, logicaHistorial, lockModelosYReservas);
    private static readonly LogicaSesion logicaSesion =
        new LogicaSesion(new AdministradorSesion(fabricaDeConexiones), logicaUsuario, logicaHistorial);
    private static readonly AccionesMenu accionesMenu = new AccionesMenu(administradorDeUsuarios,
        administradorDeModelos, administradorDeReservas, logicaUsuario, logicaHistorial, logicaModelo,
        logicaReserva, logicaSesion);

    private static readonly object lockHilosClientes = new object();
    private static readonly object lockClientesActivos = new object();
    private static readonly List<NetworkDataHelper> clientesActivos = new List<NetworkDataHelper>();
    private static readonly List<Task> tareasClientes = new List<Task>();
    private static int clientesConectados = 0;
    private static int siguienteIdCliente = 0;

    static async Task Main(string[] args)
    {
        Console.WriteLine("¡Empezando servidor!");

        IPAddress ipServidor = IPAddress.Parse(settingsManager.LeerConfig(ServidorConfig.ClaveIpServidor));
        int puertoServidor = int.Parse(settingsManager.LeerConfig(ServidorConfig.ClavePuertoServidor));
        int tiempoDeEsperaDeReserva =
            int.Parse(settingsManager.LeerConfig(ServidorConfig.ClaveTiempoDeEsperaDeReserva));

        logicaReserva.ConfigurarTiempoDeEspera(tiempoDeEsperaDeReserva);

        string carpetaComprobantes = settingsManager.LeerConfig(ServidorConfig.ClaveCarpetaComprobantes);
        if (!string.IsNullOrWhiteSpace(carpetaComprobantes))
            logicaReserva.ConfigurarCarpetaComprobantes(carpetaComprobantes);

        await logicaReserva.ReanudarReservasPendientes();

        TcpListener listener = new TcpListener(ipServidor, puertoServidor);
        listener.Start(6);

        Console.WriteLine("Esperando a que se conecten clientes...");
        Console.WriteLine("Puede escribir \"salir\" en cualquier momento para cerrar el servidor de forma controlada (se desconectarán todos los clientes).");

        Task aceptandoClientes = AceptarClientesAsync(listener);

        if (!SeEscribioSalirEnConsola())
        {
            await aceptandoClientes;
            return;
        }

        listener.Stop();
        await aceptandoClientes;

        Console.WriteLine("El servidor dejó de aceptar nuevas conexiones.");

        Console.WriteLine("Cerrando conexiones activas...");
        DesconectarClientesActivos();

        Task[] pendientes;
        lock (lockHilosClientes)
            pendientes = tareasClientes.ToArray();
        await Task.WhenAll(pendientes);

        Console.WriteLine("Servidor apagado.");
    }

    static void DesconectarClientesActivos()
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

    static async Task AceptarClientesAsync(TcpListener listener)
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

    static bool SeEscribioSalirEnConsola()
    {
        string? comandoConsola;
        while ((comandoConsola = Console.ReadLine()) != null)
        {
            if (comandoConsola.Trim().Equals("salir", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Cerrando servidor...");
                return true;
            }

            Console.WriteLine("Comando no reconocido. Escriba \"salir\" para apagar el servidor.");
        }

        return false;
    }

    static async Task ManejarClienteAsync(TcpClient clienteTcp, int clienteId)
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

    static async Task DespacharComandoAutenticadoAsync(NetworkDataHelper ndh, Comando comando, byte[] datosComando)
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
