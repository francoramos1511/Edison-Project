using System.Globalization;
using System.Net.Sockets;
using System.Net;
using System.Text;
using Common;

namespace Cliente;

class Cliente
{
    internal const string CarpetaImagenesDescargadas = "ImagenesDescargadas";
    internal static bool sesionIniciada = false;
    internal static int? sessionId = null;

    private static readonly SettingsManager settingsManager = new SettingsManager();

    static void Main(string[] args)
    {
        IPAddress ipCliente = IPAddress.Parse(settingsManager.LeerConfig(ClienteConfig.ClaveIpCliente));
        int puertoCliente = int.Parse(settingsManager.LeerConfig(ClienteConfig.ClavePuertoCliente));

        Socket socketCliente = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        IPEndPoint localEndPoint = new IPEndPoint(ipCliente, puertoCliente);
        socketCliente.Bind(localEndPoint);

        IPAddress ipServidor = IPAddress.Parse(settingsManager.LeerConfig(ServidorConfig.ClaveIpServidor));
        int puertoServidor = int.Parse(settingsManager.LeerConfig(ServidorConfig.ClavePuertoServidor));

        IPEndPoint endPointRemoto = new IPEndPoint(ipServidor, puertoServidor);
        try
        {
            socketCliente.Connect(endPointRemoto);
        }
        catch (Exception e)
        {
            Console.WriteLine("No se pudo conectar al servidor. ¡Oh no!");
            return;
        }

        Console.WriteLine("¡Conexión al servidor exitosa!");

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

        NetworkDataHelper ndh = new NetworkDataHelper(socketCliente);

        bool salir = false;
        while (!salir)
        {
            ImprimirMenu();

            string? comandoString = Console.ReadLine();
            int numeroComando;

            try
            {
                numeroComando = int.Parse(comandoString!);
            }
            catch (Exception)
            {
                Console.WriteLine("Comando no encontrado, por fávor intente de nuevo");
                continue;
            }

            Comando comando = (Comando)numeroComando;
            if (comando == Comando.Salir)
            {
                if (sesionIniciada) AccionesMenuCliente.CerrarSesion(ndh);
                break;
            }

            // Cada acción envía el comando junto con sus datos recién cuando pasaron las validaciones,
            // así una opción o un dato inválido nunca deja al servidor esperando un mensaje incompleto.
            if (comando == Comando.CargarDatosDePrueba)
            {
                salir = !AccionesMenuCliente.CargarDatosDePrueba(ndh);
                continue;
            }
            if (!sesionIniciada)
            {
                switch (comando)
                {
                    case Comando.Registrar:
                        salir = !AccionesMenuCliente.Registrar(ndh, out bool exitoRegistro);
                        if (!salir && exitoRegistro)
                            sesionIniciada = true;
                        break;
                    case Comando.IniciarSesion:
                        salir = !AccionesMenuCliente.IniciarSesion(ndh, out bool exitoLogin);
                        if (!salir && exitoLogin)
                            sesionIniciada = true;
                        break;
                    default:
                        Console.WriteLine("Opción inválida");
                        break;
                }
            }
            else
            {
                switch (comando)
                {
                    case Comando.AltaDeModelo:
                        salir = !AccionesMenuCliente.AltaDeModelo(ndh);
                        break;
                    case Comando.ModificarModelo:
                        salir = !AccionesMenuCliente.ModificarModelo(ndh);
                        break;
                    case Comando.BajaDeModelo:
                        salir = !AccionesMenuCliente.BajaDeModelo(ndh);
                        break;
                    case Comando.GenerarReserva:
                        salir = !AccionesMenuCliente.GenerarReserva(ndh);
                        break;
                    case Comando.CancelarReserva:
                        salir = !AccionesMenuCliente.CancelarReserva(ndh);
                        break;
                    case Comando.VerReservas:
                        salir = !AccionesMenuCliente.VerReservas(ndh);
                        break;
                    case Comando.BuscarVehiculo:
                        salir = !AccionesMenuCliente.BuscarVehiculo(ndh);
                        break;
                    case Comando.Historial:
                        salir = !AccionesMenuCliente.Historial(ndh);
                        break;
                    case Comando.ConsultarVehiculo:
                        salir = !AccionesMenuCliente.ConsultarVehiculo(ndh);
                        break;
                    case Comando.CerrarSesion:
                        salir = !AccionesMenuCliente.CerrarSesion(ndh);
                        break;
                    case Comando.RechazarReserva:
                        salir = !AccionesMenuCliente.RechazarReserva(ndh);
                        break;
                    /*case Comando.EnviarArchivo:
                        salir = !AccionesMenuCliente.EnviarArchivo(ndh);
                        break;*/
                    default:
                        Console.WriteLine("Opción inválida");
                        break;
                }
            }
        }

        Console.WriteLine("Cerrando sesión... ¡nos vemos!");
        try
        {
            ndh.Desconectar();
        }
        catch (Exception e) when (e is SocketException or ObjectDisposedException)
        {
            // El servidor pudo haber cerrado la conexión antes.
        }
    }

    static void ImprimirMenu()
    {
        Console.WriteLine("MENÚ DE OPCIONES");
        if (!sesionIniciada)
        {
            Console.WriteLine("1. Registrarse");
            Console.WriteLine("2. Iniciar sesión");
            Console.WriteLine("0. Salir");
            Console.WriteLine("99. Cargar datos de prueba");
            Console.Write("Seleccione una opción: ");
        }
        else
        {
            Console.WriteLine("3. Dar de alta un modelo");
            Console.WriteLine("4. Modificar un modelo");
            Console.WriteLine("5. Dar de baja un modelo");
            Console.WriteLine("6. Generar Reserva");
            Console.WriteLine("7. Cancelar Reserva");
            Console.WriteLine("8. Ver Reservas generadas");
            Console.WriteLine("9. Buscar vehículos");
            Console.WriteLine("10. Historial");
            Console.WriteLine("11. Consultar vehículo");
            Console.WriteLine("12. Rechazar Reserva");
            Console.WriteLine("13. Cerrar Sesion");
            Console.WriteLine("0. Salir");
            Console.Write("Seleccione una opción: ");
        }

        //Console.WriteLine("3. Enviar archivo");
    }
}