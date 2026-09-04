using System.Net.Sockets;
using System.Net;
using System.Text;
using Common;

namespace Servidor;

class Servidor
{
    static void Main(string[] args)
    {
        Console.WriteLine("¡Empezando servidor!");

        Socket socektServidor = new Socket(
            AddressFamily.InterNetwork,
            SocketType.Stream,
            ProtocolType.Tcp
        );
        IPEndPoint localEndPoint = new IPEndPoint(
            IPAddress.Parse("0.0.0.0"),
            6669
        );
        socektServidor.Bind(localEndPoint);
        socektServidor.Listen(6);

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
                byte[] bufferLargoMensaje = ndh.RecibirMensaje(sizeof(int));
                if(!clienteConectado) continue;

                int largoMensaje = BitConverter.ToInt32(bufferLargoMensaje);
                byte[] bufferMensaje = ndh.RecibirMensaje(largoMensaje);
                
                string mensaje = Encoding.UTF8.GetString(bufferMensaje);
                if (mensaje == "") continue;
                Console.WriteLine($"El cliente {clienteId} envió el mensaje: {mensaje}");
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