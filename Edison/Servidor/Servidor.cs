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
    private static readonly object lockUsuarios = new object();


    private static AdministradorDeUsuarios administradorDeUsuarios = new AdministradorDeUsuarios();
    private static AdministradorSesion administradorSesion = new AdministradorSesion();
    private static AdministradorDeAccionesDeUsuario administradorHistorial = new AdministradorDeAccionesDeUsuario();
    private static LogicaUsuario logicaUsuario = new LogicaUsuario(administradorDeUsuarios);
    private static LogicaHistorial logicaHistorial = new LogicaHistorial(administradorHistorial);
    private static LogicaSesion logicaSesion = new LogicaSesion(administradorSesion, logicaUsuario, logicaHistorial);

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
                        Registrar(ndh, datosComando);
                        break;
                    case Comando.IniciarSesion:
                        IniciarSesion(ndh, datosComando);
                        break;
                    case Comando.EnviarArchivo:
                        RecibirArchivo(ndh, datosComando, "test");
                        break;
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

    static void Registrar(NetworkDataHelper ndh, byte[] datos)
    {
        string datosString = Encoding.UTF8.GetString(datos);
        string[] usuarioYContrasena = datosString.Split('偵');
        string nombreDeUsuario = usuarioYContrasena[0].Trim();
        string contrasena = usuarioYContrasena[1];

        bool agregado = false;

        lock (lockUsuarios)
        {
            Usuario usuario = new Usuario();
            usuario.Nombre = nombreDeUsuario;
            usuario.Contrasena = contrasena;

            try
            {
                logicaUsuario.CrearCuenta(usuario);
                agregado = true;
            }
            catch (Exception e)
            {
                Console.WriteLine(e.Message);
            }
        }

        byte[] bufferResultado = BitConverter.GetBytes(agregado);
        ndh.EnviarMensaje(bufferResultado);
    }

    static void IniciarSesion(NetworkDataHelper ndh, byte[] datos)
    {
        string datosString = Encoding.UTF8.GetString(datos);
        string[] usuarioYContrasena = datosString.Split('偵');
        string nombreUsuario = usuarioYContrasena[0].Trim();
        string contrasena = usuarioYContrasena[1];

        bool exitoso = false;

        lock (lockUsuarios)
        {
            try
            {
                Usuario usuario = new Usuario();
                usuario.Nombre = nombreUsuario;
                usuario.Contrasena = contrasena;
                Sesion sesion = logicaSesion.IniciarSesion(usuario);
                exitoso = true;
            }
            catch (Exception e)
            {
                Console.WriteLine(e.Message);
                exitoso = false;
            }
        }

        byte[] bufferResultado = BitConverter.GetBytes(exitoso);
        ndh.EnviarMensaje(bufferResultado);
    }

    static void RecibirArchivo(NetworkDataHelper ndh, byte[] datosNombreArchivo, string? nuevoNombreParaArchivo)
    {
        string nombreArchivo = Encoding.UTF8.GetString(datosNombreArchivo);
        Console.WriteLine(nombreArchivo);
        string extensionArchivo = nombreArchivo.Split(".")[nombreArchivo.Split(".").Length - 1]; //info.Extension;
        Console.WriteLine(extensionArchivo);

        byte[] bufferLargoArchivo = ndh.RecibirMensaje(Protocolo.LargoDeLargoArchivo);
        long largoArchivo = BitConverter.ToInt64(bufferLargoArchivo);

        long desplazamiento = 0;
        long numPartes = Protocolo.CalcularCantidadDePartes(largoArchivo);
        long parteActual = 1;
        try
        {
            using (FileStreamHelper fsh = new FileStreamHelper(
                       nuevoNombreParaArchivo is not null
                           ? nuevoNombreParaArchivo + "." + extensionArchivo
                           : nombreArchivo,
                       FileMode.Create,
                       FileAccess.Write))
            {
                while (desplazamiento < largoArchivo)
                {
                    int largoParte = parteActual == numPartes
                        ? (int)(largoArchivo - desplazamiento)
                        : Protocolo.MaxLargoParteArchivo;

                    Console.WriteLine(
                        $"Recibiendo segmento #{parteActual}/{numPartes} de largo {largoParte}");

                    byte[] buffer = ndh.RecibirMensaje(largoParte);
                    fsh.Escribir(buffer);

                    desplazamiento += largoParte;
                    parteActual++;
                }
            }

            Console.WriteLine("Se recibió el archivo");
        }
        catch (Exception)
        {
            Console.WriteLine("Algo salió mal en el proceso de descarga, eliminando archivo");
            File.Delete(nombreArchivo);
        }
    }
}