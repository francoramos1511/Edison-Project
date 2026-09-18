using System.Net.Sockets;
using System.Net;
using System.Text;
using Common;
using Dominio.Administradores;
using Dominio.Excepciones;
using Dominio.Modelos;
using Dominio.Servicios;

namespace Servidor;

class Servidor
{
    private static readonly SettingsManager settingsManager = new SettingsManager();
    private static readonly object lockHilosClientes = new object();
    private static int clientesConectados = 0;

    static void Main(string[] args)
    {
        Console.WriteLine("¡Empezando servidor!");

        Socket socketServidor = new Socket(
            AddressFamily.InterNetwork,
            SocketType.Stream,
            ProtocolType.Tcp
        );

        IPAddress ipServidor = IPAddress.Parse(settingsManager.LeerConfig(ServidorConfig.ClaveIpServidor));
        int puertoServidor = int.Parse(settingsManager.LeerConfig(ServidorConfig.ClavePuertoServidor));
        int tiempoDeEsperaDeReserva =
            int.Parse(settingsManager.LeerConfig(ServidorConfig.ClaveTiempoDeEsperaDeReserva));

        AccionesMenu.logicaReserva.ConfigurarTiempoDeEspera(tiempoDeEsperaDeReserva);

        IPEndPoint localEndPoint = new IPEndPoint(ipServidor, puertoServidor);

        socketServidor.Bind(localEndPoint);
        socketServidor.Listen(6);

        Console.WriteLine("Esperando a que se conecten clientes...");

        while (true)
        {
            Socket socketCliente = socketServidor.Accept();

            lock (lockHilosClientes)
                clientesConectados++;


            int clienteId = clientesConectados;
            Thread t = new Thread(() => ManejarCliente(socketCliente, clienteId));
            t.Start();
        }
    }

    static void ManejarCliente(Socket socketCliente, int clienteId)
    {
        Console.WriteLine($"Se conectó el cliente {clienteId}, yaay");
        NetworkDataHelper ndh = new NetworkDataHelper(socketCliente);
        bool clienteConectado = true;

        do
        {
            try
            {
                byte[] bufferComando = ndh.RecibirMensaje(Protocolo.LargoComando);
                string comandoString = Encoding.UTF8.GetString(bufferComando);
                Comando comando = (Comando)int.Parse(comandoString);

                byte[] bufferLargoDatosComando = ndh.RecibirMensaje(sizeof(int));
                int largoDatosComando = BitConverter.ToInt32(bufferLargoDatosComando);
                byte[] datosComando = ndh.RecibirMensaje(largoDatosComando);

                switch (comando)
                {
                    case Comando.Registrar:
                        AccionesMenu.Registrar(ndh, datosComando);
                        break;
                    case Comando.IniciarSesion:
                        AccionesMenu.IniciarSesion(ndh, datosComando);
                        break;
                    /*case Comando.EnviarArchivo:
                        AccionesMenu.RecibirArchivo(ndh, datosComando, "test");
                        break;*/
                    default:
                        DespacharComandoAutenticado(ndh, comando, datosComando);
                        break;
                }
            }
            catch (SocketException exception)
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
        ndh.Desconectar();

        lock (lockHilosClientes)
        {
            clientesConectados--;
        }
    }

    static void DespacharComandoAutenticado(NetworkDataHelper ndh, Comando comando, byte[] datosComando)
    {
        if (datosComando.Length < sizeof(int))
        {
            ndh.EnviarRespuesta(CodigoResultado.SesionInvalida);
            return;
        }

        int idSesion = BitConverter.ToInt32(datosComando, 0);
        byte[] datosSinSesion = datosComando[sizeof(int)..];

        Usuario usuario;
        try
        {
            usuario = AccionesMenu.logicaSesion.ElUsuarioEstaValidado(idSesion);
        }
        catch (SesionInvalidaException)
        {
            ndh.EnviarRespuesta(CodigoResultado.SesionInvalida);
            return;
        }

        switch (comando)
        {
            case Comando.CerrarSesion:
                AccionesMenu.CerrarSesion(ndh, idSesion);
                break;
            case Comando.AltaDeModelo:
                AccionesMenu.AltaDeModelo(ndh, usuario, datosSinSesion);
                break;
            case Comando.ModificarModelo:
                AccionesMenu.ModificarModelo(ndh, usuario, datosSinSesion);
                break;
            case Comando.BajaDeModelo:
                AccionesMenu.BajaDeModelo(ndh, usuario, datosSinSesion);
                break;
            case Comando.GenerarReserva:
                AccionesMenu.GenerarReserva(ndh, usuario, datosSinSesion);
                break;
            case Comando.CancelarReserva:
                AccionesMenu.CancelarReserva(ndh, usuario, datosSinSesion);
                break;
            case Comando.VerReservas:
                AccionesMenu.VerReservas(ndh, usuario, datosSinSesion);
                break;
            case Comando.BuscarVehiculo:
                AccionesMenu.BuscarVehiculo(ndh, usuario, datosSinSesion);
                break;
            default:
                ndh.EnviarRespuesta(CodigoResultado.OperacionInvalida);
                break;
        }
    }
}