using System.Net.Sockets;
using System.Net;
using System.Text;
using Common;
using Dominio.Administradores;
using Dominio.Servicios;

namespace Servidor;

class Servidor
{
    private static readonly SettingsManager settingsManager = new SettingsManager();

    static void Main(string[] args)
    {
        Console.WriteLine("¡Empezando servidor!");

        Socket socektServidor = new Socket(
            AddressFamily.InterNetwork,
            SocketType.Stream,
            ProtocolType.Tcp
        );

        IPAddress ipServidor = IPAddress.Parse(settingsManager.LeerConfig(ServidorConfig.ClaveIpServidor));
        int puertoServidor = int.Parse(settingsManager.LeerConfig(ServidorConfig.ClavePuertoServidor));

        IPEndPoint localEndPoint = new IPEndPoint(ipServidor, puertoServidor);

        socektServidor.Bind(localEndPoint);
        socektServidor.Listen(6);

        AdministradorDeUsuarios administradorDeUsuarios = new AdministradorDeUsuarios();
        AdministradorSesion administradorSesion = new AdministradorSesion();
        AdministradorDeAccionesDeUsuario administradorHistorial = new AdministradorDeAccionesDeUsuario();
        LogicaUsuario logicaUsuario = new LogicaUsuario(administradorDeUsuarios);
        LogicaHistorial logicaHistorial = new LogicaHistorial(administradorHistorial);
        LogicaSesion logicaSesion = new LogicaSesion(administradorSesion, logicaUsuario, logicaHistorial);

        int clientesConectados = 0;
        while (true)
        {
            Socket socketCliente = socektServidor.Accept();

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
                byte[] bufferLargoNombreArchivo = ndh.RecibirMensaje(Protocolo.LargoDeLargoNombreArchivo);
                int largoNombreArchivo = BitConverter.ToInt32(bufferLargoNombreArchivo);

                byte[] bufferNombreArchivo = ndh.RecibirMensaje(largoNombreArchivo);
                string nombreArchivo = Encoding.UTF8.GetString(bufferNombreArchivo);

                byte[] bufferLargoArchivo = ndh.RecibirMensaje(Protocolo.LargoDeLargoArchivo);
                long largoArchivo = BitConverter.ToInt64(bufferLargoArchivo);

                long desplazamiento = 0;
                long numPartes = Protocolo.CalcularCantidadDePartes(largoArchivo);
                long parteActual = 1;

                try
                {
                    using (FileStreamHelper fsh = new FileStreamHelper(
                               nombreArchivo,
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
                }
                catch (Exception)
                {
                    Console.WriteLine("Algo salió mal en el proceso de descarga, eliminando archivo");
                    File.Delete(nombreArchivo);
                }

                Console.WriteLine("Se recibió el archivo");

                /*
                byte[] bufferLargoMensaje = ndh.RecibirMensaje(sizeof(int));
                if(!clienteConectado) continue;

                int largoMensaje = BitConverter.ToInt32(bufferLargoMensaje);
                byte[] bufferMensaje = ndh.RecibirMensaje(largoMensaje);

                string mensaje = Encoding.UTF8.GetString(bufferMensaje);
                if (mensaje == "") continue;
                Console.WriteLine($"El cliente {clienteId} envió el mensaje: {mensaje}");

                switch (mensaje)
                {
                    case "1":
                        Console.WriteLine($"Comenzando logica de inicio de Sesión");
                        break;
                    case "2":
                        Console.WriteLine($"Comenzando logica de registro de Usuario");

                        break;
                }*/
            }
            catch (SocketException exception)
            {
                clienteConectado = false;
                continue;
            }
        } while (clienteConectado);

        Console.WriteLine($"El cliente {clienteId} dijo chauchas");
        ndh.Desconectar();
    }
}