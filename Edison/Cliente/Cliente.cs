using System.Net.Sockets;
using System.Net;
using System.Text;
using Common;

namespace Cliente;

class Cliente
{
    static void Main(string[] args)
    {
        Console.WriteLine(@"                                  _.-=""-    _
                              _.-""   _-    | ||""""""""""""--._______     _..
                  ___.===""""""""-._____-,,,,,,`-''---- """"""""       """""""""" __'
            _.--""""     __        '             o \         __       [__|
         _-""======.--""""  """"--.========================.--""""  """"--.======:
        ]    [w] : /        \ : |=================|  : /        \ : [w] :
        V________:|          |: |=================|  :|          |:  _-""
         V_______: \        / :_|================/___: \        / :_-""
                    ""-____-""                            ""-____-""");
        Console.WriteLine(@"
 /$$$$$$$  /$$                                                   /$$       /$$          
| $$__  $$|__/                                                  |__/      | $$          
| $$  \ $$ /$$  /$$$$$$  /$$$$$$$  /$$    /$$ /$$$$$$  /$$$$$$$  /$$  /$$$$$$$  /$$$$$$ 
| $$$$$$$ | $$ /$$__  $$| $$__  $$|  $$  /$$//$$__  $$| $$__  $$| $$ /$$__  $$ /$$__  $$
| $$__  $$| $$| $$$$$$$$| $$  \ $$ \  $$/$$/| $$$$$$$$| $$  \ $$| $$| $$  | $$| $$  \ $$
| $$  \ $$| $$| $$_____/| $$  | $$  \  $$$/ | $$_____/| $$  | $$| $$| $$  | $$| $$  | $$
| $$$$$$$/| $$|  $$$$$$$| $$  | $$   \  $/  |  $$$$$$$| $$  | $$| $$|  $$$$$$$|  $$$$$$/
|_______/ |__/ \_______/|__/  |__/    \_/    \_______/|__/  |__/|__/ \_______/ \______/ 
");

        Socket socketCliente = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        IPEndPoint localEndPoint = new IPEndPoint(IPAddress.Parse("0.0.0.0"), 0);
        socketCliente.Bind(localEndPoint);

        IPEndPoint endPointRemoto = new IPEndPoint(IPAddress.Parse("127.0.0.1"), 6669);
        socketCliente.Connect(endPointRemoto);
        Console.WriteLine("Conectado al servidor :D");
        
        NetworkDataHelper ndh = new NetworkDataHelper(socketCliente);

        bool salir = false;
        while (!salir)
        {
            Console.Write("Ingrese mensaje para enviar al servidor: ");
            string mensaje = Console.ReadLine();
            
            if (mensaje == "salir") 
                salir = true;
            
            Byte[] bufferMensaje = Encoding.UTF8.GetBytes(mensaje);

            int largoMensaje = bufferMensaje.Length;
            byte[] bufferLargoMensaje = BitConverter.GetBytes(largoMensaje);

            ndh.EnviarMensaje(bufferLargoMensaje);
            ndh.EnviarMensaje(bufferMensaje);

            Console.WriteLine($"Mensaje enviado: {mensaje}");
        }

        ndh.Desconectar();
    }
}