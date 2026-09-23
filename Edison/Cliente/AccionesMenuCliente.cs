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
            ndh.EnviarMensaje(bufferComando);
        }
        catch (SocketException)
        {
            Cliente.sessionId = null;
            Cliente.sesionIniciada = false;
            return;
        }

        CerrarSesionComandoYaEnviado(ndh);
    }

    internal static void CerrarSesionComandoYaEnviado(NetworkDataHelper ndh)
    {
        if (!Cliente.sessionId.HasValue)
            return;

        try
        {
            byte[] datosComando = ConstruirDatosAutenticados(Array.Empty<byte>());
            byte[] bufferLargoDatosComando = BitConverter.GetBytes(datosComando.Length);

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
        Console.Write("Nombre del modelo a reservar: ");
        string nombreModelo = (Console.ReadLine() ?? "").Trim();

        byte[] datosComando = ConstruirDatosAutenticados(Encoding.UTF8.GetBytes(nombreModelo));
        byte[] bufferLargoDatosComando = BitConverter.GetBytes(datosComando.Length);

        try
        {
            ndh.EnviarMensaje(bufferLargoDatosComando);
            ndh.EnviarMensaje(datosComando);

            Console.WriteLine("Solicitud enviada, la reserva queda pendiente. Esperando la respuesta del servidor...");

            (CodigoResultado codigo, byte[] datosRespuesta) = ndh.RecibirRespuesta();
            switch (codigo)
            {
                case CodigoResultado.Ok:
                    Console.WriteLine(Encoding.UTF8.GetString(datosRespuesta));
                    break;
                case CodigoResultado.ModeloNoEncontrado:
                    Console.WriteLine("No existe un modelo con ese nombre.");
                    break;
                case CodigoResultado.SesionInvalida:
                    Console.WriteLine("La sesión expiró. Volvé a iniciar sesión.");
                    Cliente.sesionIniciada = false;
                    Cliente.sessionId = null;
                    break;
                default:
                    Console.WriteLine("No se pudo generar la reserva.");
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

    internal static bool CancelarReserva(NetworkDataHelper ndh)
    {
        Console.Write("Id de la reserva a cancelar: ");
        string idReserva = (Console.ReadLine() ?? "").Trim();

        byte[] datosComando = ConstruirDatosAutenticados(Encoding.UTF8.GetBytes(idReserva));
        byte[] bufferLargoDatosComando = BitConverter.GetBytes(datosComando.Length);

        try
        {
            ndh.EnviarMensaje(bufferLargoDatosComando);
            ndh.EnviarMensaje(datosComando);

            (CodigoResultado codigo, byte[] datosRespuesta) = ndh.RecibirRespuesta();
            switch (codigo)
            {
                case CodigoResultado.Ok:
                    Console.WriteLine("Reserva cancelada correctamente.");
                    Console.WriteLine(Encoding.UTF8.GetString(datosRespuesta));
                    break;
                case CodigoResultado.NoAutorizado:
                    Console.WriteLine("Solo el usuario que hizo la reserva puede cancelarla.");
                    break;
                case CodigoResultado.OperacionInvalida:
                    Console.WriteLine(
                        "No se pudo cancelar la reserva. Revisá el id: puede que no exista, o que la reserva ya esté cancelada o rechazada.");
                    break;
                case CodigoResultado.SesionInvalida:
                    Console.WriteLine("La sesión expiró. Volvé a iniciar sesión.");
                    Cliente.sesionIniciada = false;
                    Cliente.sessionId = null;
                    break;
                default:
                    Console.WriteLine("No se pudo cancelar la reserva.");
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

    internal static bool BuscarVehiculo(NetworkDataHelper ndh)
    {
        Console.WriteLine("Filtros de búsqueda (se combinan entre sí, enter para omitir cada uno):");
        Console.Write("Texto en el nombre o la descripción: ");
        string texto = (Console.ReadLine() ?? "").Trim();
        string precioMinimo = LeerFiltroDecimal("Precio mínimo");
        string precioMaximo = LeerFiltroDecimal("Precio máximo");
        string fechaLimite = LeerFiltroFecha("Fecha de entrega máxima");

        string datosTexto = string.Join('偵', new[]
        {
            texto,
            precioMinimo,
            precioMaximo,
            fechaLimite
        });

        byte[] datosComando = ConstruirDatosAutenticados(Encoding.UTF8.GetBytes(datosTexto));
        byte[] bufferLargoDatosComando = BitConverter.GetBytes(datosComando.Length);

        try
        {
            ndh.EnviarMensaje(bufferLargoDatosComando);
            ndh.EnviarMensaje(datosComando);

            (CodigoResultado codigo, byte[] datosRespuesta) = ndh.RecibirRespuesta();
            switch (codigo)
            {
                case CodigoResultado.Ok:
                    string modelos = Encoding.UTF8.GetString(datosRespuesta);
                    Console.WriteLine(string.IsNullOrWhiteSpace(modelos)
                        ? "No se encontraron vehículos con esos criterios."
                        : modelos);
                    break;
                case CodigoResultado.SesionInvalida:
                    Console.WriteLine("La sesión expiró. Volvé a iniciar sesión.");
                    Cliente.sesionIniciada = false;
                    Cliente.sessionId = null;
                    break;
                default:
                    Console.WriteLine("No se pudo realizar la búsqueda.");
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

    public static bool VerReservas(NetworkDataHelper ndh)
    {
        byte[] datosComando = ConstruirDatosAutenticados(new byte[0]);
        byte[] bufferLargoDatosComando = BitConverter.GetBytes(datosComando.Length);

        try
        {
            ndh.EnviarMensaje(bufferLargoDatosComando);
            ndh.EnviarMensaje(datosComando);

            (CodigoResultado codigo, byte[] datosRespuesta) = ndh.RecibirRespuesta();
            switch (codigo)
            {
                case CodigoResultado.Ok:
                    string reservas = Encoding.UTF8.GetString(datosRespuesta);
                    Console.WriteLine(string.IsNullOrWhiteSpace(reservas)
                        ? "Aun no tienes reservas generadas."
                        : reservas);
                    break;
                case CodigoResultado.SesionInvalida:
                    Console.WriteLine("La sesión expiró. Volvé a iniciar sesión.");
                    Cliente.sesionIniciada = false;
                    Cliente.sessionId = null;
                    break;
                default:
                    Console.WriteLine("No se pudo realizar la acción.");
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

    private static string LeerFiltroDecimal(string etiqueta)
    {
        Console.Write($"{etiqueta}: ");
        string entrada = (Console.ReadLine() ?? "").Trim();
        if (entrada.Length == 0)
            return "";

        if (!decimal.TryParse(entrada, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal valor))
        {
            Console.WriteLine("Valor inválido, se omite este filtro.");
            return "";
        }

        return valor.ToString(CultureInfo.InvariantCulture);
    }

    private static string LeerFiltroFecha(string etiqueta)
    {
        Console.Write($"{etiqueta} (yyyy-MM-dd): ");
        string entrada = (Console.ReadLine() ?? "").Trim();
        if (entrada.Length == 0)
            return "";

        if (!DateTime.TryParse(entrada, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime valor))
        {
            Console.WriteLine("Fecha inválida, se omite este filtro.");
            return "";
        }

        return valor.ToString("o", CultureInfo.InvariantCulture);
    }


    internal static bool ConsultarVehiculo(NetworkDataHelper ndh)
    {
        Console.Write("Nombre del modelo a consultar: ");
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

            (CodigoResultado codigo, byte[] datosRespuesta) = ndh.RecibirRespuesta();
            switch (codigo)
            {
                case CodigoResultado.Ok:
                    string[] campos = Encoding.UTF8.GetString(datosRespuesta).Split('偵');
                    string nombreModelo = campos[0];
                    string descripcion = campos[1];
                    decimal precio = decimal.Parse(campos[2], CultureInfo.InvariantCulture);
                    DateTime fechaEntrega = DateTime.Parse(campos[3], CultureInfo.InvariantCulture);
                    int stockInicial = int.Parse(campos[4]);
                    int unidadesReservadas = int.Parse(campos[5]);
                    int unidadesDisponibles = int.Parse(campos[6]);
                    bool disponible = campos[7] == "1";
                    bool tieneImagen = campos[8] == "1";

                    Console.WriteLine($"Nombre: {nombreModelo}");
                    Console.WriteLine($"Descripción: {descripcion}");
                    Console.WriteLine($"Precio: {precio.ToString(CultureInfo.InvariantCulture)}");
                    Console.WriteLine($"Fecha de entrega prometida: {fechaEntrega:yyyy-MM-dd}");
                    Console.WriteLine($"Stock inicial: {stockInicial}");
                    Console.WriteLine($"Unidades reservadas: {unidadesReservadas}");
                    Console.WriteLine($"Unidades disponibles: {unidadesDisponibles}");
                    Console.WriteLine($"Disponible: {(disponible ? "Sí" : "No")}");

                    if (tieneImagen)
                    {
                        Directory.CreateDirectory(Cliente.CarpetaImagenesDescargadas);
                        string rutaImagen = RecibirArchivo(ndh,
                            Path.Combine(Cliente.CarpetaImagenesDescargadas, nombreModelo));
                        Console.WriteLine($"Imagen descargada en: {rutaImagen}");
                    }

                    break;
                case CodigoResultado.ModeloNoEncontrado:
                    Console.WriteLine("No existe un modelo con ese nombre.");
                    break;
                case CodigoResultado.SesionInvalida:
                    Console.WriteLine("La sesión expiró. Volvé a iniciar sesión.");
                    Cliente.sesionIniciada = false;
                    Cliente.sessionId = null;
                    break;
                default:
                    Console.WriteLine("No se pudo consultar el modelo.");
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

    internal static bool Historial(NetworkDataHelper ndh)
    {
        byte[] datosComando = ConstruirDatosAutenticados(Array.Empty<byte>());
        byte[] bufferLargoDatosComando = BitConverter.GetBytes(datosComando.Length);

        try
        {
            ndh.EnviarMensaje(bufferLargoDatosComando);
            ndh.EnviarMensaje(datosComando);

            (CodigoResultado codigo, byte[] datosRespuesta) = ndh.RecibirRespuesta();
            switch (codigo)
            {
                case CodigoResultado.Ok:
                    string datosTexto = Encoding.UTF8.GetString(datosRespuesta);
                    if (string.IsNullOrEmpty(datosTexto))
                    {
                        Console.WriteLine("No hay actividad registrada.");
                        break;
                    }

                    string[] acciones = datosTexto.Split('\n');
                    foreach (string accionTexto in acciones)
                    {
                        string[] campos = accionTexto.Split('偵');
                        string tipo = campos[0];
                        string detalle = campos[1];
                        DateTime fecha = DateTime.Parse(campos[2], CultureInfo.InvariantCulture);

                        Console.WriteLine(
                            $"[{fecha:yyyy-MM-dd HH:mm}] {tipo}{(string.IsNullOrEmpty(detalle) ? "" : $" - {detalle}")}");
                    }

                    break;
                case CodigoResultado.SesionInvalida:
                    Console.WriteLine("La sesión expiró. Volvé a iniciar sesión.");
                    Cliente.sesionIniciada = false;
                    Cliente.sessionId = null;
                    break;
                default:
                    Console.WriteLine("No se pudo consultar el historial.");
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

    internal static string RecibirArchivo(NetworkDataHelper ndh, string? nuevoNombreParaArchivo)
    {
        byte[] bufferLargoNombreArchivo = ndh.RecibirMensaje(sizeof(int));
        int largoNombreArchivo = BitConverter.ToInt32(bufferLargoNombreArchivo);
        byte[] datosNombreArchivo = ndh.RecibirMensaje(largoNombreArchivo);

        string nombreArchivo = Encoding.UTF8.GetString(datosNombreArchivo);
        string extensionArchivo = nombreArchivo.Split(".")[nombreArchivo.Split(".").Length - 1];
        string nombreFinal = nuevoNombreParaArchivo is not null
            ? nuevoNombreParaArchivo + "." + extensionArchivo
            : nombreArchivo;

        byte[] bufferLargoArchivo = ndh.RecibirMensaje(Protocolo.LargoDeLargoArchivo);
        long largoArchivo = BitConverter.ToInt64(bufferLargoArchivo);

        long desplazamiento = 0;
        long numPartes = Protocolo.CalcularCantidadDePartes(largoArchivo);
        long parteActual = 1;
        try
        {
            using (FileStreamHelper fsh = new FileStreamHelper(nombreFinal, FileMode.Create, FileAccess.Write))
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
            return nombreFinal;
        }
        catch (Exception)
        {
            Console.WriteLine("Algo salió mal en el proceso de descarga, eliminando archivo");
            File.Delete(nombreFinal);
            throw;
        }
    }

    public static bool RechazarReserva(NetworkDataHelper ndh)
    {
        Console.Write("Id de la reserva a rechazar: ");
        string idReserva = (Console.ReadLine() ?? "").Trim();

        byte[] datosComando = ConstruirDatosAutenticados(Encoding.UTF8.GetBytes(idReserva));
        byte[] bufferLargoDatosComando = BitConverter.GetBytes(datosComando.Length);

        try
        {
            ndh.EnviarMensaje(bufferLargoDatosComando);
            ndh.EnviarMensaje(datosComando);

            (CodigoResultado codigo, byte[] datosRespuesta) = ndh.RecibirRespuesta();
            switch (codigo)
            {
                case CodigoResultado.Ok:
                    Console.WriteLine("Reserva rechazada correctamente.");
                    Console.WriteLine(Encoding.UTF8.GetString(datosRespuesta));
                    break;
                case CodigoResultado.NoAutorizado:
                    Console.WriteLine("Solo el usuario dueño del modelo puede rechazar la reserva.");
                    break;
                case CodigoResultado.OperacionInvalida:
                    Console.WriteLine(
                        "No se pudo rechazar la reserva. Revisá el id: puede que no exista, o que la reserva ya esté cancelada o rechazada.");
                    break;
                case CodigoResultado.SesionInvalida:
                    Console.WriteLine("La sesión expiró. Volvé a iniciar sesión.");
                    Cliente.sesionIniciada = false;
                    Cliente.sessionId = null;
                    break;
                default:
                    Console.WriteLine("No se pudo cancelar la reserva.");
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

    public static void CargarDatosDePrueba(NetworkDataHelper ndh)
    {
        try
        {
            (CodigoResultado codigo, byte[] datosRespuesta) = ndh.RecibirRespuesta();

            if (codigo == CodigoResultado.Ok)
            {
                Console.WriteLine(Encoding.UTF8.GetString(datosRespuesta));
            }
            else
            {
                Console.WriteLine("No se pudieron generar los datos de prueba.");
                Console.WriteLine(Encoding.UTF8.GetString(datosRespuesta));
            }
        }
        catch (SocketException)
        {
            Console.WriteLine("Conexión interrumpida");
        }
    }
}