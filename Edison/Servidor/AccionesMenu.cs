using System.Text;
using Common;
using Dominio.Administradores;
using Dominio.Modelos;
using Dominio.Servicios;

namespace Servidor;

class AccionesMenu
{
    private static readonly object lockUsuarios = new object();
    
    private static AdministradorDeUsuarios administradorDeUsuarios = new AdministradorDeUsuarios();
    private static AdministradorSesion administradorSesion = new AdministradorSesion();
    private static AdministradorDeAccionesDeUsuario administradorHistorial = new AdministradorDeAccionesDeUsuario();
    private static LogicaUsuario logicaUsuario = new LogicaUsuario(administradorDeUsuarios);
    private static LogicaHistorial logicaHistorial = new LogicaHistorial(administradorHistorial);
    private static LogicaSesion logicaSesion = new LogicaSesion(administradorSesion, logicaUsuario, logicaHistorial);
    
    
    public static void Registrar(NetworkDataHelper ndh, byte[] datos)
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
                usuario = logicaUsuario.CrearCuenta(usuario);
                Sesion sesion = logicaSesion.IniciarSesion(usuario);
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

    public static void IniciarSesion(NetworkDataHelper ndh, byte[] datos)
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

    public static void RecibirArchivo(NetworkDataHelper ndh, byte[] datosNombreArchivo, string? nuevoNombreParaArchivo)
    {
        string nombreArchivo = Encoding.UTF8.GetString(datosNombreArchivo);
        Console.WriteLine(nombreArchivo);
        string extensionArchivo = nombreArchivo.Split(".")[nombreArchivo.Split(".").Length - 1]; 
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