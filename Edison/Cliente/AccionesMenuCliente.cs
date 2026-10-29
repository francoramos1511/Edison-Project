using System.Globalization;
using System.Net.Sockets;
using System.Text;
using Common;

namespace Cliente;

class AccionesMenuCliente
{
    internal static async Task<(bool continuar, bool exito)> RegistrarAsync(NetworkDataHelper ndh)
    {
        Console.Write("Escriba el nombre de usuario: ");
        string? nombreUsuario = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(nombreUsuario))
        {
            Console.WriteLine("El nombre de usuario no puede estar vacio.");
            return (true, false);
        }

        Console.Write("Escriba la contraseña: ");
        string? contrasena = Console.ReadLine();
        if (string.IsNullOrEmpty(contrasena))
        {
            Console.WriteLine("La contraseña de usuario no puede estar vacia.");
            return (true, false);
        }

        string usuarioYContrasena = nombreUsuario + "偵" + contrasena;
        byte[] datosComando = Encoding.UTF8.GetBytes(usuarioYContrasena);

        try
        {
            await ndh.EnviarComandoAsync(Comando.Registrar, datosComando);

            (CodigoResultado codigo, byte[] datosRespuesta) = await ndh.RecibirRespuestaAsync();
            bool exito = codigo == CodigoResultado.Ok;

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

            return (true, exito);
        }
        catch (Exception e) when (e is SocketException or IOException)
        {
            Console.WriteLine("Conexión interrumpida");
            return (false, false);
        }
    }

    internal static async Task<(bool continuar, bool exito)> IniciarSesionAsync(NetworkDataHelper ndh)
    {
        Console.Write("Escriba el nombre de usuario: ");
        string? nombreUsuario = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(nombreUsuario))
        {
            Console.WriteLine("El nombre de usuario no puede estar vacio.");
            return (true, false);
        }

        Console.Write("Escriba la contraseña: ");
        string? contrasena = Console.ReadLine();
        if (string.IsNullOrEmpty(contrasena))
        {
            Console.WriteLine("La contraseña de usuario no puede estar vacia.");
            return (true, false);
        }

        string usuarioYContrasena = nombreUsuario + "偵" + contrasena;
        byte[] datosComando = Encoding.UTF8.GetBytes(usuarioYContrasena);

        try
        {
            await ndh.EnviarComandoAsync(Comando.IniciarSesion, datosComando);

            (CodigoResultado codigo, byte[] datosRespuesta) = await ndh.RecibirRespuestaAsync();
            bool exito = codigo == CodigoResultado.Ok;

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

            return (true, exito);
        }
        catch (Exception e) when (e is SocketException or IOException)
        {
            Console.WriteLine("Conexión interrumpida");
            return (false, false);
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

    internal static async Task<bool> CerrarSesionAsync(NetworkDataHelper ndh)
    {
        bool conectado = true;
        if (Cliente.sessionId.HasValue)
        {
            try
            {
                await ndh.EnviarComandoAsync(Comando.CerrarSesion, ConstruirDatosAutenticados(Array.Empty<byte>()));
                await ndh.RecibirRespuestaAsync();
                Console.WriteLine("Sesión cerrada correctamente.");
            }
            catch (Exception e) when (e is SocketException or IOException)
            {
                Console.WriteLine("Conexión interrumpida");
                conectado = false;
            }
        }

        Cliente.sessionId = null;
        Cliente.sesionIniciada = false;
        return conectado;
    }

    internal static async Task<bool> ModificarModeloAsync(NetworkDataHelper ndh)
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
                out decimal precio) || precio < 0)
        {
            Console.WriteLine("Precio inválido, debe ser un número mayor o igual a 0 (use punto para decimales).");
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
        if (!int.TryParse(Console.ReadLine(), out int stockInicial) || stockInicial <= 0)
        {
            Console.WriteLine("Stock inválido, debe ser un entero mayor a 0.");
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

        try
        {
            await ndh.EnviarComandoAsync(Comando.ModificarModelo, datosComando);

            if (rutaImagen != null)
                await EnviarArchivoAdjuntoAsync(ndh, rutaImagen);

            (CodigoResultado codigo, byte[] _) = await ndh.RecibirRespuestaAsync();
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
                    Console.WriteLine("No se pudo modificar el modelo: el stock no puede ser menor a la cantidad de reservas activas.");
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
        catch (Exception e) when (e is SocketException or IOException)
        {
            Console.WriteLine("Conexión interrumpida");
            return false;
        }
    }

    internal static async Task<bool> BajaDeModeloAsync(NetworkDataHelper ndh)
    {
        Console.Write("Nombre del modelo a dar de baja: ");
        string? nombre = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(nombre))
        {
            Console.WriteLine("El nombre no puede estar vacío.");
            return true;
        }

        byte[] datosComando = ConstruirDatosAutenticados(Encoding.UTF8.GetBytes(nombre));

        try
        {
            await ndh.EnviarComandoAsync(Comando.BajaDeModelo, datosComando);

            (CodigoResultado codigo, byte[] _) = await ndh.RecibirRespuestaAsync();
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
        catch (Exception e) when (e is SocketException or IOException)
        {
            Console.WriteLine("Conexión interrumpida");
            return false;
        }
    }

    internal static async Task EnviarArchivoAdjuntoAsync(NetworkDataHelper ndh, string rutaArchivo)
    {
        FileInfo info = new FileInfo(rutaArchivo);
        string nombreArchivo = info.Name;

        byte[] bufferMensaje = Encoding.UTF8.GetBytes(nombreArchivo);
        int largoMensaje = bufferMensaje.Length;
        byte[] bufferLargoMensaje = BitConverter.GetBytes(largoMensaje);

        await ndh.EnviarMensajeAsync(bufferLargoMensaje);
        await ndh.EnviarMensajeAsync(bufferMensaje);

        long largoArchivo = info.Length;
        byte[] bufferLargoArchivo = BitConverter.GetBytes(largoArchivo);
        long numPartes = Protocolo.CalcularCantidadDePartes(largoArchivo);
        long desplazamiento = 0;
        long parteActual = 1;

        await ndh.EnviarMensajeAsync(bufferLargoArchivo);

        using (FileStreamHelper fsh = new FileStreamHelper(rutaArchivo, FileMode.Open, FileAccess.Read))
        {
            while (desplazamiento < largoArchivo)
            {
                int largoParte = parteActual == numPartes
                    ? (int)(largoArchivo - desplazamiento)
                    : Protocolo.MaxLargoParteArchivo;
                Console.WriteLine($"Enviando segmento #{parteActual}/{numPartes} de largo {largoParte}");
                byte[] buffer = await fsh.LeerAsync(largoParte);
                await ndh.EnviarMensajeAsync(buffer);

                desplazamiento += largoParte;
                parteActual++;
            }
        }
    }

    internal static async Task<bool> AltaDeModeloAsync(NetworkDataHelper ndh)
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
                out decimal precio) || precio < 0)
        {
            Console.WriteLine("Precio inválido, debe ser un número mayor o igual a 0 (use punto para decimales).");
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
        if (!int.TryParse(Console.ReadLine(), out int stockInicial) || stockInicial <= 0)
        {
            Console.WriteLine("Stock inválido, debe ser un entero mayor a 0.");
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

        try
        {
            await ndh.EnviarComandoAsync(Comando.AltaDeModelo, datosComando);

            if (rutaImagen != null)
                await EnviarArchivoAdjuntoAsync(ndh, rutaImagen);

            (CodigoResultado codigo, byte[] _) = await ndh.RecibirRespuestaAsync();
            switch (codigo)
            {
                case CodigoResultado.Ok:
                    Console.WriteLine("Modelo dado de alta correctamente.");
                    break;
                case CodigoResultado.ModeloExistente:
                    Console.WriteLine("Ya existe un modelo con ese nombre.");
                    break;
                case CodigoResultado.OperacionInvalida:
                    Console.WriteLine("Datos inválidos: el precio no puede ser negativo y el stock debe ser mayor a 0.");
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
        catch (Exception e) when (e is SocketException or IOException)
        {
            Console.WriteLine("Conexión interrumpida");
            return false;
        }
    }

    internal static async Task<bool> GenerarReservaAsync(NetworkDataHelper ndh)
    {
        Console.Write("Nombre del modelo a reservar: ");
        string nombreModelo = (Console.ReadLine() ?? "").Trim();

        byte[] datosComando = ConstruirDatosAutenticados(Encoding.UTF8.GetBytes(nombreModelo));

        try
        {
            await ndh.EnviarComandoAsync(Comando.GenerarReserva, datosComando);

            (CodigoResultado codigo, byte[] datosRespuesta) = await ndh.RecibirRespuestaAsync();
            switch (codigo)
            {
                case CodigoResultado.Ok:
                    Console.WriteLine(Encoding.UTF8.GetString(datosRespuesta));
                    Console.WriteLine("La reserva se confirmará o rechazará en unos segundos. Consultá su estado con la opción 8.");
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
        catch (Exception e) when (e is SocketException or IOException)
        {
            Console.WriteLine("Conexión interrumpida");
            return false;
        }
    }

    internal static async Task<bool> CancelarReservaAsync(NetworkDataHelper ndh)
    {
        Console.Write("Id de la reserva a cancelar: ");
        string idReserva = (Console.ReadLine() ?? "").Trim();

        byte[] datosComando = ConstruirDatosAutenticados(Encoding.UTF8.GetBytes(idReserva));

        try
        {
            await ndh.EnviarComandoAsync(Comando.CancelarReserva, datosComando);

            (CodigoResultado codigo, byte[] datosRespuesta) = await ndh.RecibirRespuestaAsync();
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
        catch (Exception e) when (e is SocketException or IOException)
        {
            Console.WriteLine("Conexión interrumpida");
            return false;
        }
    }

    internal static async Task<bool> BuscarVehiculoAsync(NetworkDataHelper ndh)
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

        try
        {
            await ndh.EnviarComandoAsync(Comando.BuscarVehiculo, datosComando);

            (CodigoResultado codigo, byte[] datosRespuesta) = await ndh.RecibirRespuestaAsync();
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
        catch (Exception e) when (e is SocketException or IOException)
        {
            Console.WriteLine("Conexión interrumpida");
            return false;
        }
    }

    public static async Task<bool> VerReservasAsync(NetworkDataHelper ndh)
    {
        byte[] datosComando = ConstruirDatosAutenticados(new byte[0]);

        try
        {
            await ndh.EnviarComandoAsync(Comando.VerReservas, datosComando);

            (CodigoResultado codigo, byte[] datosRespuesta) = await ndh.RecibirRespuestaAsync();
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
        catch (Exception e) when (e is SocketException or IOException)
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


    internal static async Task<bool> ConsultarVehiculoAsync(NetworkDataHelper ndh)
    {
        Console.Write("Nombre del modelo a consultar: ");
        string? nombre = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(nombre))
        {
            Console.WriteLine("El nombre no puede estar vacío.");
            return true;
        }

        byte[] datosComando = ConstruirDatosAutenticados(Encoding.UTF8.GetBytes(nombre));

        try
        {
            await ndh.EnviarComandoAsync(Comando.ConsultarVehiculo, datosComando);

            (CodigoResultado codigo, byte[] datosRespuesta) = await ndh.RecibirRespuestaAsync();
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
                    Console.WriteLine($"Tiene imagen: {(tieneImagen ? "Sí" : "No")}");

                    if (tieneImagen)
                    {
                        Console.Write("¿Desea descargar la imagen? (s/n): ");
                        string respuesta = (Console.ReadLine() ?? "").Trim();
                        if (respuesta.Equals("s", StringComparison.OrdinalIgnoreCase))
                            await DescargarImagenAsync(ndh, nombreModelo);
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
        catch (Exception e) when (e is SocketException or IOException)
        {
            Console.WriteLine("Conexión interrumpida");
            return false;
        }
    }

    private static async Task DescargarImagenAsync(NetworkDataHelper ndh, string nombreModelo)
    {
        byte[] datosComando = ConstruirDatosAutenticados(Encoding.UTF8.GetBytes(nombreModelo));
        await ndh.EnviarComandoAsync(Comando.DescargarImagen, datosComando);

        (CodigoResultado codigo, byte[] _) = await ndh.RecibirRespuestaAsync();
        switch (codigo)
        {
            case CodigoResultado.Ok:
                Directory.CreateDirectory(Cliente.CarpetaImagenesDescargadas);
                string nombreSeguro = string.Concat(nombreModelo.Split(Path.GetInvalidFileNameChars()));
                string rutaImagen = await RecibirArchivoAsync(ndh,
                    Path.Combine(Cliente.CarpetaImagenesDescargadas, nombreSeguro));
                Console.WriteLine($"Imagen descargada en: {Path.GetFullPath(rutaImagen)}");
                break;
            case CodigoResultado.ModeloNoEncontrado:
                Console.WriteLine("El modelo ya no existe.");
                break;
            case CodigoResultado.OperacionInvalida:
                Console.WriteLine("El modelo ya no tiene imagen.");
                break;
            case CodigoResultado.SesionInvalida:
                Console.WriteLine("La sesión expiró. Volvé a iniciar sesión.");
                Cliente.sesionIniciada = false;
                Cliente.sessionId = null;
                break;
            default:
                Console.WriteLine("No se pudo descargar la imagen.");
                break;
        }
    }

    internal static async Task<bool> HistorialAsync(NetworkDataHelper ndh)
    {
        byte[] datosComando = ConstruirDatosAutenticados(Array.Empty<byte>());

        try
        {
            await ndh.EnviarComandoAsync(Comando.Historial, datosComando);

            (CodigoResultado codigo, byte[] datosRespuesta) = await ndh.RecibirRespuestaAsync();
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
        catch (Exception e) when (e is SocketException or IOException)
        {
            Console.WriteLine("Conexión interrumpida");
            return false;
        }
    }

    internal static async Task<string> RecibirArchivoAsync(NetworkDataHelper ndh, string? nuevoNombreParaArchivo)
    {
        byte[] bufferLargoNombreArchivo = await ndh.RecibirMensajeAsync(sizeof(int));
        int largoNombreArchivo = BitConverter.ToInt32(bufferLargoNombreArchivo);
        byte[] datosNombreArchivo = await ndh.RecibirMensajeAsync(largoNombreArchivo);

        string nombreArchivo = Encoding.UTF8.GetString(datosNombreArchivo);
        string extensionArchivo = nombreArchivo.Split(".")[nombreArchivo.Split(".").Length - 1];
        string nombreFinal = nuevoNombreParaArchivo is not null
            ? nuevoNombreParaArchivo + "." + extensionArchivo
            : nombreArchivo;

        byte[] bufferLargoArchivo = await ndh.RecibirMensajeAsync(Protocolo.LargoDeLargoArchivo);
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

                    byte[] buffer = await ndh.RecibirMensajeAsync(largoParte);
                    await fsh.EscribirAsync(buffer);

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

    public static async Task<bool> RechazarReservaAsync(NetworkDataHelper ndh)
    {
        Console.Write("Id de la reserva a rechazar: ");
        string idReserva = (Console.ReadLine() ?? "").Trim();

        byte[] datosComando = ConstruirDatosAutenticados(Encoding.UTF8.GetBytes(idReserva));

        try
        {
            await ndh.EnviarComandoAsync(Comando.RechazarReserva, datosComando);

            (CodigoResultado codigo, byte[] datosRespuesta) = await ndh.RecibirRespuestaAsync();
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
                    Console.WriteLine("No se pudo rechazar la reserva.");
                    break;
            }

            return true;
        }
        catch (Exception e) when (e is SocketException or IOException)
        {
            Console.WriteLine("Conexión interrumpida");
            return false;
        }
    }

    public static async Task<bool> CargarDatosDePruebaAsync(NetworkDataHelper ndh)
    {
        try
        {
            await ndh.EnviarComandoAsync(Comando.CargarDatosDePrueba, Array.Empty<byte>());
            (CodigoResultado codigo, byte[] datosRespuesta) = await ndh.RecibirRespuestaAsync();

            if (codigo == CodigoResultado.Ok)
            {
                Console.WriteLine(Encoding.UTF8.GetString(datosRespuesta));
            }
            else if (codigo == CodigoResultado.OperacionInvalida)
            {
                Console.WriteLine("Los datos de prueba ya fueron cargados.");
            }
            else
            {
                Console.WriteLine("No se pudieron generar los datos de prueba.");
            }

            return true;
        }
        catch (Exception e) when (e is SocketException or IOException)
        {
            Console.WriteLine("Conexión interrumpida");
            return false;
        }
    }
}