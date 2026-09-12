using System.Net.Sockets;
using System.Net;
using System.Text;
using Common;
using Dominio.Administradores;
using Dominio.Modelos;
using Dominio.Servicios;

namespace Servidor;

class Servidor
{
    private static readonly SettingsManager settingsManager = new SettingsManager();
    private static readonly int maxClientesPermitidos = 6;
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

        IPEndPoint localEndPoint = new IPEndPoint(ipServidor, puertoServidor);

        socketServidor.Bind(localEndPoint);
        socketServidor.Listen(6);

        Console.WriteLine("Esperando a que se conecten clientes...");

        while (clientesConectados < maxClientesPermitidos)
        {
            Socket socketCliente = socketServidor.Accept();

            lock (lockHilosClientes)
                clientesConectados++;


            int clienteId = clientesConectados;
            Thread t = new Thread(() => ManejarCliente(socketCliente, clienteId));
            t.Start();
        }

        socketServidor.Close();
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
                byte[] bufferTipoMensaje = ndh.RecibirMensaje(Protocolo.LargoTipoMensaje);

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
}