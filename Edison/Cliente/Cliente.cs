using System.Net.Sockets;
using System.Net;
using System.Text;
using Common;

namespace Cliente;

class Cliente
{
    private static readonly SettingsManager settingsManager = new SettingsManager(); 
    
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

        IPAddress ipCliente = IPAddress.Parse(settingsManager.LeerConfig(ClienteConfig.ClaveIpCliente));
        int puertoCliente = int.Parse(settingsManager.LeerConfig(ClienteConfig.ClavePuertoCliente));
        
        Socket socketCliente = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        IPEndPoint localEndPoint = new IPEndPoint(ipCliente, puertoCliente);
        socketCliente.Bind(localEndPoint);
        
        IPAddress ipServidor = IPAddress.Parse(settingsManager.LeerConfig(ServidorConfig.ClaveIpServidor));
        int puertoServidor = int.Parse(settingsManager.LeerConfig(ServidorConfig.ClavePuertoServidor));
        
        IPEndPoint endPointRemoto = new IPEndPoint(ipServidor, puertoServidor);
        socketCliente.Connect(endPointRemoto);
        
        
        Console.WriteLine("¡Conexión al servidor exitosa!");
        Console.WriteLine(@"
¿Que deseas hacer?
    1 - Iniciar Sesión
    2 - Crear Usuario");
        
        NetworkDataHelper ndh = new NetworkDataHelper(socketCliente);

        bool salir = false;
        while (!salir)
        {
            Console.Write("Ingrese acción o ruta: ");
            string mensaje = Console.ReadLine();
            
            FileInfo info = new FileInfo(mensaje);
            string nombreArchivo = info.Name;
            
            
            Byte[] bufferMensaje = Encoding.UTF8.GetBytes(nombreArchivo);
            int largoMensaje = bufferMensaje.Length;
            byte[] bufferLargoMensaje = BitConverter.GetBytes(largoMensaje);

            ndh.EnviarMensaje(bufferLargoMensaje);
            ndh.EnviarMensaje(bufferMensaje);

            long largoArchivo = info.Length;
            byte[] bufferLargoArchivo = BitConverter.GetBytes(largoArchivo);
            long numPartes = Protocolo.CalcularCantidadDePartes(largoArchivo);
            long desplazamiento = 0;
            long parteActual = 1;
            
            ndh.EnviarMensaje(bufferLargoArchivo);

            using (FileStreamHelper fsh = new FileStreamHelper(mensaje, FileMode.Open, FileAccess.Read))
            {
                while (desplazamiento < largoArchivo)
                {
                    int largoParte = parteActual == numPartes
                        ? (int)(largoArchivo - desplazamiento)
                        : Protocolo.MaxLargoParteArchivo;
                    Console.WriteLine($"Enviando segmente #{parteActual}/{numPartes} de largo {largoParte}");
                    byte[] buffer = fsh.Leer(largoParte);
                    ndh.EnviarMensaje(buffer);

                    desplazamiento += largoParte;
                    parteActual++;
                }
            }

            /*
            if (mensaje == "salir")
                salir = true;

            Byte[] bufferMensaje = Encoding.UTF8.GetBytes(mensaje);

            int largoMensaje = bufferMensaje.Length;
            byte[] bufferLargoMensaje = BitConverter.GetBytes(largoMensaje);

            ndh.EnviarMensaje(bufferLargoMensaje);
            ndh.EnviarMensaje(bufferMensaje);

            Console.WriteLine($"Mensaje enviado: {mensaje}");*/
        }

        ndh.Desconectar();
    }
}