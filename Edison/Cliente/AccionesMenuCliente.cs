using System.Globalization;
using System.Net.Sockets;
using System.Text;
using Common;

namespace Cliente;

class AccionesMenuCliente
{
    internal static bool Registrar(NetworkDataHelper ndh, out bool exito)
    {
        exito = false;
        Console.Write("Escriba el nombre de usuario: ");
        string? nombreUsuario = Console.ReadLine();
        if (string.IsNullOrEmpty(nombreUsuario))
        {
            Console.WriteLine("El nombre de usuario no puede estar vacio.");
            return true;
        }

        Console.Write("Escriba la contraseña: ");
        string? contrasena = Console.ReadLine();
        if (string.IsNullOrEmpty(contrasena))
        {
            Console.WriteLine("La contraseña de usuario no puede estar vacia.");
            return true;
        }

        string usuarioYContrasena = nombreUsuario + "偵" + contrasena;
        byte[] datosComando = Encoding.UTF8.GetBytes(usuarioYContrasena);
        int largoDatosComando = datosComando.Length;
        byte[] bufferLargoDatosComando = BitConverter.GetBytes(largoDatosComando);

        try
        {
            ndh.EnviarMensaje(bufferLargoDatosComando);
            ndh.EnviarMensaje(datosComando);

            (CodigoResultado codigo, byte[] datosRespuesta) = ndh.RecibirRespuesta();
            exito = codigo == CodigoResultado.Ok;

            if (exito)
            {
                Cliente.sessionId = BitConverter.ToInt32(datosRespuesta, 0);
                Console.WriteLine($@"Usuario registrado correctamente, bienvenido ¡{nombreUsuario}!");
            }
            else if (codigo == CodigoResultado.UsuarioExistente)
            {
                Console.WriteLine("Lo sentimos, el nombre de usuario ya existe.");
                Console.WriteLine("Intenta nuevamente con uno nuevo.");
            }
            else
            {
                Console.WriteLine("No se pudo completar el registro. Por favor intenta de nuevo.");
            }

            return true;
        }
        catch (SocketException)
        {
            Console.WriteLine("Conexión interrumpida");
            return false;
        }
    }

    internal static bool IniciarSesion(NetworkDataHelper ndh, out bool exito)
    {
        exito = false;
        Console.Write("Escriba el nombre de usuario: ");
        string? nombreUsuario = Console.ReadLine();
        if (string.IsNullOrEmpty(nombreUsuario))
        {
            Console.WriteLine("El nombre de usuario no puede estar vacio.");
            return true;
        }

        Console.Write("Escriba la contraseña: ");
        string? contrasena = Console.ReadLine();
        if (string.IsNullOrEmpty(contrasena))
        {
            Console.WriteLine("La contraseña de usuario no puede estar vacia.");
            return true;
        }

        string usuarioYContrasena = nombreUsuario + "偵" + contrasena;
        byte[] datosComando = Encoding.UTF8.GetBytes(usuarioYContrasena);
        int largoDatosComando = datosComando.Length;
        byte[] bufferLargoDatosComando = BitConverter.GetBytes(largoDatosComando);

        try
        {
            ndh.EnviarMensaje(bufferLargoDatosComando);
            ndh.EnviarMensaje(datosComando);

            (CodigoResultado codigo, byte[] datosRespuesta) = ndh.RecibirRespuesta();
            exito = codigo == CodigoResultado.Ok;

            if (exito)
            {
                Cliente.sessionId = BitConverter.ToInt32(datosRespuesta, 0);
                Console.WriteLine($"Sesión iniciada. ¡Bienvenido {nombreUsuario}");
            }
            else if (codigo == CodigoResultado.CredencialesInvalidas)
            {
                Console.WriteLine("Lo sentimos, no se pudo iniciar sesión. Por favor intenta de nuevo.");
            }
            else
            {
                Console.WriteLine("Ocurrió un error inesperado. Por favor intenta de nuevo.");
            }

            return true;
        }
        catch (SocketException)
        {
            Console.WriteLine("Conexión interrumpida");
            return false;
        }
    }

    internal static byte[] ConstruirDatosAutenticados(byte[] datosAdicionales)
    {
        byte[] bufferSesion = BitConverter.GetBytes(Cliente.sessionId ?? 0);
        byte[] datosCompletos = new byte[bufferSesion.Length + datosAdicionales.Length];
        Buffer.BlockCopy(bufferSesion, 0, datosCompletos, 0, bufferSesion.Length);
        Buffer.BlockCopy(datosAdicionales, 0, datosCompletos, bufferSesion.Length, datosAdicionales.Length);
        return datosCompletos;
    }

    internal static void CerrarSesion(NetworkDataHelper ndh)
    {
        if (!Cliente.sessionId.HasValue)
            return;

        try
        {
            byte[] bufferComando = Encoding.UTF8.GetBytes(((int)Comando.CerrarSesion).ToString("D2"));
            byte[] datosComando = ConstruirDatosAutenticados(Array.Empty<byte>());
            byte[] bufferLargoDatosComando = BitConverter.GetBytes(datosComando.Length);

            ndh.EnviarMensaje(bufferComando);
            ndh.EnviarMensaje(bufferLargoDatosComando);
            ndh.EnviarMensaje(datosComando);
            ndh.RecibirRespuesta();
        }
        catch (SocketException)
        {
        }

        Cliente.sessionId = null;
        Cliente.sesionIniciada = false;
    }

    internal static bool EnviarArchivo(NetworkDataHelper ndh)
    {
        try
        {
            Console.Write("Ingrese ruta del archivo: ");
            string? rutaArchivo = Console.ReadLine();
            if (rutaArchivo == null)
            {
                Console.WriteLine("La ruta no puede estar vacia.");
                return true;
            }

            rutaArchivo = rutaArchivo.Trim().Trim('"');

            if (!File.Exists(rutaArchivo))
            {
                Console.WriteLine("No encontramos el archivo. Por favor intenta nuevamente");
                return true;
            }

            EnviarArchivoAdjunto(ndh, rutaArchivo);

            Console.WriteLine("¡Se envió el archivo correctamente!");
            return true;
        }
        catch (SocketException)
        {
            Console.WriteLine("Conexión interrumpida");
            return false;
        }
    }

    internal static bool ModificarModelo(NetworkDataHelper ndh)
    {
        Console.Write("Nombre del modelo a modificar: ");
        string? nombre = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(nombre))
        {
            Console.WriteLine("El nombre no puede estar vacío.");
            return true;
        }

        Console.Write("Nueva descripción: ");
        string descripcion = Console.ReadLine() ?? "";

        Console.Write("Nuevo precio: ");
        if (!decimal.TryParse(Console.ReadLine(), NumberStyles.Number, CultureInfo.InvariantCulture,
                out decimal precio))
        {
            Console.WriteLine("Precio inválido.");
            return true;
        }

        Console.Write("Nueva fecha de entrega (yyyy-MM-dd): ");
        if (!DateTime.TryParse(Console.ReadLine(), CultureInfo.InvariantCulture, DateTimeStyles.None,
                out DateTime fechaEntrega))
        {
            Console.WriteLine("Fecha inválida.");
            return true;
        }

        Console.Write("Nuevo stock inicial: ");
        if (!int.TryParse(Console.ReadLine(), out int stockInicial))
        {
            Console.WriteLine("Stock inválido.");
            return true;
        }

        Console.Write("Ruta de la nueva imagen (opcional, enter para mantener la actual): ");
        string? rutaImagen = Console.ReadLine();
        rutaImagen = string.IsNullOrWhiteSpace(rutaImagen) ? null : rutaImagen.Trim().Trim('"');
        if (rutaImagen != null && !File.Exists(rutaImagen))
        {
            Console.WriteLine("No encontramos el archivo de imagen. Se mantiene la imagen actual.");
            rutaImagen = null;
        }

        string datosTexto = string.Join('偵', new[]
        {
            nombre,
            descripcion,
            precio.ToString(CultureInfo.InvariantCulture),
            fechaEntrega.ToString("o", CultureInfo.InvariantCulture),
            stockInicial.ToString(),
            rutaImagen != null ? "1" : "0"
        });

        byte[] datosComando = ConstruirDatosAutenticados(Encoding.UTF8.GetBytes(datosTexto));
        byte[] bufferLargoDatosComando = BitConverter.GetBytes(datosComando.Length);

        try
        {
            ndh.EnviarMensaje(bufferLargoDatosComando);
            ndh.EnviarMensaje(datosComando);

            if (rutaImagen != null)
                EnviarArchivoAdjunto(ndh, rutaImagen);

            (CodigoResultado codigo, byte[] _) = ndh.RecibirRespuesta();
            switch (codigo)
            {
                case CodigoResultado.Ok:
                    Console.WriteLine("Modelo modificado correctamente.");
                    break;
                case CodigoResultado.ModeloNoEncontrado:
                    Console.WriteLine("No existe un modelo con ese nombre.");
                    break;
                case CodigoResultado.NoAutorizado:
                    Console.WriteLine("Solo el usuario que creó el modelo puede modificarlo.");
                    break;
                case CodigoResultado.OperacionInvalida:
                    Console.WriteLine("No se pudo modificar el modelo (stock o disponibilidad inválidos).");
                    break;
                case CodigoResultado.SesionInvalida:
                    Console.WriteLine("La sesión expiró. Volvé a iniciar sesión.");
                    Cliente.sesionIniciada = false;
                    Cliente.sessionId = null;
                    break;
                default:
                    Console.WriteLine("No se pudo modificar el modelo.");
                    break;
            }

            return true;
        }
        catch (SocketException)
        {
            Console.WriteLine("Conexión interrumpida");
            return false;
        }
    }

    internal static bool BajaDeModelo(NetworkDataHelper ndh)
    {
        Console.Write("Nombre del modelo a dar de baja: ");
        string? nombre = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(nombre))
        {
            Console.WriteLine("El nombre no puede estar vacío.");
            return true;
        }

        byte[] datosComando = ConstruirDatosAutenticados(Encoding.UTF8.GetBytes(nombre));
        byte[] bufferLargoDatosComando = BitConverter.GetBytes(datosComando.Length);

        try
        {
            ndh.EnviarMensaje(bufferLargoDatosComando);
            ndh.EnviarMensaje(datosComando);

            (CodigoResultado codigo, byte[] _) = ndh.RecibirRespuesta();
            switch (codigo)
            {
                case CodigoResultado.Ok:
                    Console.WriteLine("Modelo dado de baja correctamente.");
                    break;
                case CodigoResultado.ModeloNoEncontrado:
                    Console.WriteLine("No existe un modelo con ese nombre.");
                    break;
                case CodigoResultado.NoAutorizado:
                    Console.WriteLine("Solo el usuario que creó el modelo puede eliminarlo.");
                    break;
                case CodigoResultado.OperacionInvalida:
                    Console.WriteLine("No se puede eliminar un modelo con reservas activas.");
                    break;
                case CodigoResultado.SesionInvalida:
                    Console.WriteLine("La sesión expiró. Volvé a iniciar sesión.");
                    Cliente.sesionIniciada = false;
                    Cliente.sessionId = null;
                    break;
                default:
                    Console.WriteLine("No se pudo dar de baja el modelo.");
                    break;
            }

            return true;
        }
        catch (SocketException)
        {
            Console.WriteLine("Conexión interrumpida");
            return false;
        }
    }

    internal static void EnviarArchivoAdjunto(NetworkDataHelper ndh, string rutaArchivo)
    {
        FileInfo info = new FileInfo(rutaArchivo);
        string nombreArchivo = info.Name;

        byte[] bufferMensaje = Encoding.UTF8.GetBytes(nombreArchivo);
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

        using (FileStreamHelper fsh = new FileStreamHelper(rutaArchivo, FileMode.Open, FileAccess.Read))
        {
            while (desplazamiento < largoArchivo)
            {
                int largoParte = parteActual == numPartes
                    ? (int)(largoArchivo - desplazamiento)
                    : Protocolo.MaxLargoParteArchivo;
                Console.WriteLine($"Enviando segmento #{parteActual}/{numPartes} de largo {largoParte}");
                byte[] buffer = fsh.Leer(largoParte);
                ndh.EnviarMensaje(buffer);

                desplazamiento += largoParte;
                parteActual++;
            }
        }
    }

    internal static bool AltaDeModelo(NetworkDataHelper ndh)
    {
        Console.Write("Nombre del modelo: ");
        string? nombre = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(nombre))
        {
            Console.WriteLine("El nombre no puede estar vacío.");
            return true;
        }

        Console.Write("Descripción: ");
        string descripcion = Console.ReadLine() ?? "";

        Console.Write("Precio: ");
        if (!decimal.TryParse(Console.ReadLine(), NumberStyles.Number, CultureInfo.InvariantCulture,
                out decimal precio))
        {
            Console.WriteLine("Precio inválido.");
            return true;
        }

        Console.Write("Fecha de entrega (yyyy-MM-dd): ");
        if (!DateTime.TryParse(Console.ReadLine(), CultureInfo.InvariantCulture, DateTimeStyles.None,
                out DateTime fechaEntrega))
        {
            Console.WriteLine("Fecha inválida.");
            return true;
        }

        Console.Write("Stock inicial: ");
        if (!int.TryParse(Console.ReadLine(), out int stockInicial))
        {
            Console.WriteLine("Stock inválido.");
            return true;
        }

        Console.Write("Ruta de imagen (opcional, enter para omitir): ");
        string? rutaImagen = Console.ReadLine();
        rutaImagen = string.IsNullOrWhiteSpace(rutaImagen) ? null : rutaImagen.Trim().Trim('"');
        if (rutaImagen != null && !File.Exists(rutaImagen))
        {
            Console.WriteLine("No encontramos el archivo de imagen. Se continúa sin imagen.");
            rutaImagen = null;
        }

        string datosTexto = string.Join('偵', new[]
        {
            nombre,
            descripcion,
            precio.ToString(CultureInfo.InvariantCulture),
            fechaEntrega.ToString("o", CultureInfo.InvariantCulture),
            stockInicial.ToString(),
            rutaImagen != null ? "1" : "0"
        });

        byte[] datosComando = ConstruirDatosAutenticados(Encoding.UTF8.GetBytes(datosTexto));
        byte[] bufferLargoDatosComando = BitConverter.GetBytes(datosComando.Length);

        try
        {
            ndh.EnviarMensaje(bufferLargoDatosComando);
            ndh.EnviarMensaje(datosComando);

            if (rutaImagen != null)
                EnviarArchivoAdjunto(ndh, rutaImagen);

            (CodigoResultado codigo, byte[] _) = ndh.RecibirRespuesta();
            switch (codigo)
            {
                case CodigoResultado.Ok:
                    Console.WriteLine("Modelo dado de alta correctamente.");
                    break;
                case CodigoResultado.ModeloExistente:
                    Console.WriteLine("Ya existe un modelo con ese nombre.");
                    break;
                case CodigoResultado.SesionInvalida:
                    Console.WriteLine("La sesión expiró. Volvé a iniciar sesión.");
                    Cliente.sesionIniciada = false;
                    Cliente.sessionId = null;
                    break;
                default:
                    Console.WriteLine("No se pudo dar de alta el modelo.");
                    break;
            }

            return true;
        }
        catch (SocketException)
        {
            Console.WriteLine("Conexión interrumpida");
            return false;
        }
    }

    internal static bool GenerarReserva(NetworkDataHelper ndh)
    {
        byte[] datosComando = ConstruirDatosAutenticados(Array.Empty<byte>());
        byte[] bufferLargoDatosComando = BitConverter.GetBytes(datosComando.Length);

        ndh.EnviarMensaje(bufferLargoDatosComando);
        ndh.EnviarMensaje(datosComando);

        Console.WriteLine("Estos son los modelos disponibles:");

        (CodigoResultado codigo, byte[] datosRespuesta) =
            ndh.RecibirRespuesta();

        string modelos = "";
        if (codigo == CodigoResultado.Ok)
            modelos = Encoding.UTF8.GetString(datosRespuesta);
        else
            Console.WriteLine($"Error: {codigo}");

        Console.WriteLine("Seleccione un modelo para descargar la imagen");

        string nombreModeloAReservar = "";
        while (nombreModeloAReservar == "")
        {
            Console.WriteLine(modelos);

            Console.Write(
                "Escriba el nombre del modelo para ver más información de este o 'Filtrar´ Para filtrar los resultados: ");
            nombreModeloAReservar = Console.ReadLine().Trim().ToLower();
            if (nombreModeloAReservar == "filtrar")
            {
                Console.WriteLine("Seleccione opciones para filtrar (separar cada opcion con ,):");
                Console.WriteLine("1. Filtrar por texto.");
                Console.WriteLine("2. Filtrar por precio.");
                Console.WriteLine("3. Filtrar por fecha.");
                Console.WriteLine("4. Volver.");
                string opcionesSeleccionadas = Console.ReadLine();
                string[] opcionesPosibles = { "1", "2", "3" };

                if (opcionesSeleccionadas == null || Array.IndexOf(opcionesPosibles, opcionesSeleccionadas) > 0)
                {
                    nombreModeloAReservar = "";
                    continue;
                }

                ndh.EnviarMensaje(BitConverter.GetBytes("F".Length));
                ndh.EnviarMensaje("F"u8.ToArray());
                ndh.EnviarMensaje(BitConverter.GetBytes(opcionesSeleccionadas.Length));
                ndh.EnviarMensaje(Encoding.UTF8.GetBytes(opcionesSeleccionadas));
            }
        }

        Console.WriteLine($"Intentando reservar modelo {nombreModeloAReservar}...");

        ndh.EnviarMensaje(BitConverter.GetBytes(nombreModeloAReservar.Length));
        ndh.EnviarMensaje(Encoding.UTF8.GetBytes(nombreModeloAReservar));

        return true;
    }
}