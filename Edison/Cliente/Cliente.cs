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

    static async Task Main(string[] args)
    {
        IPAddress ipCliente = IPAddress.Parse(settingsManager.LeerConfig(ClienteConfig.ClaveIpCliente));
        int puertoCliente = int.Parse(settingsManager.LeerConfig(ClienteConfig.ClavePuertoCliente));

        IPEndPoint localEndPoint = new IPEndPoint(ipCliente, puertoCliente);
        TcpClient clienteTcp = new TcpClient(localEndPoint);

        IPAddress ipServidor = IPAddress.Parse(settingsManager.LeerConfig(ServidorConfig.ClaveIpServidor));
        int puertoServidor = int.Parse(settingsManager.LeerConfig(ServidorConfig.ClavePuertoServidor));

        try
        {
            await clienteTcp.ConnectAsync(ipServidor, puertoServidor);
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

        NetworkDataHelper ndh = new NetworkDataHelper(clienteTcp);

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
                if (sesionIniciada) await AccionesMenuCliente.CerrarSesionAsync(ndh);
                break;
            }

            if (comando == Comando.CargarDatosDePrueba)
            {
                salir = !await AccionesMenuCliente.CargarDatosDePruebaAsync(ndh);
                continue;
            }
            if (!sesionIniciada)
            {
                switch (comando)
                {
                    case Comando.Registrar:
                        (bool continuarRegistro, bool exitoRegistro) = await AccionesMenuCliente.RegistrarAsync(ndh);
                        salir = !continuarRegistro;
                        if (!salir && exitoRegistro)
                            sesionIniciada = true;
                        break;
                    case Comando.IniciarSesion:
                        (bool continuarLogin, bool exitoLogin) = await AccionesMenuCliente.IniciarSesionAsync(ndh);
                        salir = !continuarLogin;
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
                        salir = !await AccionesMenuCliente.AltaDeModeloAsync(ndh);
                        break;
                    case Comando.ModificarModelo:
                        salir = !await AccionesMenuCliente.ModificarModeloAsync(ndh);
                        break;
                    case Comando.BajaDeModelo:
                        salir = !await AccionesMenuCliente.BajaDeModeloAsync(ndh);
                        break;
                    case Comando.GenerarReserva:
                        salir = !await AccionesMenuCliente.GenerarReservaAsync(ndh);
                        break;
                    case Comando.CancelarReserva:
                        salir = !await AccionesMenuCliente.CancelarReservaAsync(ndh);
                        break;
                    case Comando.VerReservas:
                        salir = !await AccionesMenuCliente.VerReservasAsync(ndh);
                        break;
                    case Comando.BuscarVehiculo:
                        salir = !await AccionesMenuCliente.BuscarVehiculoAsync(ndh);
                        break;
                    case Comando.Historial:
                        salir = !await AccionesMenuCliente.HistorialAsync(ndh);
                        break;
                    case Comando.ConsultarVehiculo:
                        salir = !await AccionesMenuCliente.ConsultarVehiculoAsync(ndh);
                        break;
                    case Comando.CerrarSesion:
                        salir = !await AccionesMenuCliente.CerrarSesionAsync(ndh);
                        break;
                    case Comando.RechazarReserva:
                        salir = !await AccionesMenuCliente.RechazarReservaAsync(ndh);
                        break;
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
        catch (SocketException)
        {
            Console.WriteLine("La conexión con el servidor ya estaba cerrada.");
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
    }
}