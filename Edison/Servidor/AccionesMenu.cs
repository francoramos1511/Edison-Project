using System.Globalization;
using System.Linq;
using System.Text;
using Common;
using Dominio.Administradores;
using Dominio.Excepciones;
using Dominio.Modelos;
using Dominio.Servicios;

namespace Servidor;

class AccionesMenu
{
    private const string CarpetaImagenes = "Imagenes";

    private static AdministradorDeUsuarios administradorDeUsuarios = new AdministradorDeUsuarios();
    private static AdministradorSesion administradorSesion = new AdministradorSesion();
    private static AdministradorDeAccionesDeUsuario administradorHistorial = new AdministradorDeAccionesDeUsuario();
    private static AdministradorDeModelos administradorDeModelos = new AdministradorDeModelos();
    private static AdministradorDeReservas administradorDeReservas = new AdministradorDeReservas();
    private static readonly object lockModelosYReservas = new();
    private static LogicaUsuario logicaUsuario = new LogicaUsuario(administradorDeUsuarios);
    private static LogicaHistorial logicaHistorial = new LogicaHistorial(administradorHistorial);

    private static LogicaModelo logicaModelo = new LogicaModelo(administradorDeModelos, administradorDeReservas,
        logicaHistorial, lockModelosYReservas);

    internal static LogicaReserva logicaReserva = new LogicaReserva(administradorDeReservas, administradorDeModelos,
        logicaHistorial, lockModelosYReservas);

    internal static LogicaSesion logicaSesion = new LogicaSesion(administradorSesion, logicaUsuario, logicaHistorial);


    public static void Registrar(NetworkDataHelper ndh, byte[] datos)
    {
        string datosString = Encoding.UTF8.GetString(datos);
        string[] usuarioYContrasena = datosString.Split('偵');
        string nombreDeUsuario = usuarioYContrasena[0].Trim();
        string contrasena = usuarioYContrasena[1];

        Usuario usuario = new Usuario();
        usuario.Nombre = nombreDeUsuario;
        usuario.Contrasena = contrasena;

        try
        {
            usuario = logicaUsuario.CrearCuenta(usuario);
            Sesion sesion = logicaSesion.IniciarSesion(usuario);
            ndh.EnviarRespuesta(CodigoResultado.Ok, BitConverter.GetBytes(sesion.Id));
        }
        catch (UsuarioExistenteException e)
        {
            Console.WriteLine(e.Message);
            ndh.EnviarRespuesta(CodigoResultado.UsuarioExistente);
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
            ndh.EnviarRespuesta(CodigoResultado.ErrorInterno);
        }
    }

    public static void IniciarSesion(NetworkDataHelper ndh, byte[] datos)
    {
        string datosString = Encoding.UTF8.GetString(datos);
        string[] usuarioYContrasena = datosString.Split('偵');
        string nombreUsuario = usuarioYContrasena[0].Trim();
        string contrasena = usuarioYContrasena[1];

        try
        {
            Usuario usuario = new Usuario();
            usuario.Nombre = nombreUsuario;
            usuario.Contrasena = contrasena;
            Sesion sesion = logicaSesion.IniciarSesion(usuario);
            ndh.EnviarRespuesta(CodigoResultado.Ok, BitConverter.GetBytes(sesion.Id));
        }
        catch (CredencialesInvalidasException e)
        {
            Console.WriteLine(e.Message);
            ndh.EnviarRespuesta(CodigoResultado.CredencialesInvalidas);
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
            ndh.EnviarRespuesta(CodigoResultado.ErrorInterno);
        }
    }

    public static void CerrarSesion(NetworkDataHelper ndh, int idSesion)
    {
        try
        {
            logicaSesion.CerrarSesion(idSesion);
            ndh.EnviarRespuesta(CodigoResultado.Ok);
        }
        catch (SesionInvalidaException e)
        {
            Console.WriteLine(e.Message);
            ndh.EnviarRespuesta(CodigoResultado.SesionInvalida);
        }
    }

    public static void AltaDeModelo(NetworkDataHelper ndh, Usuario usuario, byte[] datos)
    {
        string[] campos = Encoding.UTF8.GetString(datos).Split('偵');
        string nombre = campos[0].Trim();
        string descripcion = campos[1];
        decimal precio = decimal.Parse(campos[2], CultureInfo.InvariantCulture);
        DateTime fechaEntrega = DateTime.Parse(campos[3], CultureInfo.InvariantCulture);
        int stockInicial = int.Parse(campos[4]);
        bool tieneImagen = campos[5] == "1";

        string? imagenGuardada = null;
        if (tieneImagen)
        {
            try
            {
                imagenGuardada = RecibirImagenDeModelo(ndh, nombre);
            }
            catch (Exception e)
            {
                Console.WriteLine(e.Message);
                ndh.EnviarRespuesta(CodigoResultado.ErrorInterno);
                return;
            }
        }

        try
        {
            Modelo modelo = new Modelo
            {
                Nombre = nombre,
                Descripcion = descripcion,
                Precio = precio,
                FechaDeEntregaPrometida = fechaEntrega,
                StockInicial = stockInicial,
                Imagen = imagenGuardada
            };

            logicaModelo.AgregarModelo(usuario, modelo);
            ndh.EnviarRespuesta(CodigoResultado.Ok);
        }
        catch (ModeloExistenteException e)
        {
            Console.WriteLine(e.Message);
            BorrarImagenSiExiste(imagenGuardada);
            ndh.EnviarRespuesta(CodigoResultado.ModeloExistente);
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
            BorrarImagenSiExiste(imagenGuardada);
            ndh.EnviarRespuesta(CodigoResultado.ErrorInterno);
        }
    }

    public static void ModificarModelo(NetworkDataHelper ndh, Usuario usuario, byte[] datos)
    {
        string[] campos = Encoding.UTF8.GetString(datos).Split('偵');
        string nombre = campos[0].Trim();
        string descripcion = campos[1];
        decimal precio = decimal.Parse(campos[2], CultureInfo.InvariantCulture);
        DateTime fechaEntrega = DateTime.Parse(campos[3], CultureInfo.InvariantCulture);
        int stockInicial = int.Parse(campos[4]);
        bool reemplazaImagen = campos[5] == "1";

        string? imagenAnterior = null;
        try
        {
            imagenAnterior = logicaModelo.ConsultarModelo(nombre).Modelo.Imagen;
        }
        catch (Exception)
        {
        }

        string? imagenNueva = null;
        if (reemplazaImagen)
        {
            try
            {
                imagenNueva = RecibirImagenDeModelo(ndh, nombre);
            }
            catch (Exception e)
            {
                Console.WriteLine(e.Message);
                ndh.EnviarRespuesta(CodigoResultado.ErrorInterno);
                return;
            }
        }

        try
        {
            Modelo modeloModificado = new Modelo
            {
                Nombre = nombre,
                Descripcion = descripcion,
                Precio = precio,
                FechaDeEntregaPrometida = fechaEntrega,
                StockInicial = stockInicial,
                Imagen = imagenNueva
            };

            logicaModelo.ModificarModelo(usuario, modeloModificado);

            if (reemplazaImagen && imagenAnterior != null && imagenAnterior != imagenNueva)
                BorrarImagenSiExiste(imagenAnterior);

            ndh.EnviarRespuesta(CodigoResultado.Ok);
        }
        catch (ModeloNoEncontradoException e)
        {
            Console.WriteLine(e.Message);
            BorrarImagenSiExiste(imagenNueva);
            ndh.EnviarRespuesta(CodigoResultado.ModeloNoEncontrado);
        }
        catch (NoAutorizadoException e)
        {
            Console.WriteLine(e.Message);
            BorrarImagenSiExiste(imagenNueva);
            ndh.EnviarRespuesta(CodigoResultado.NoAutorizado);
        }
        catch (OperacionInvalidaException e)
        {
            Console.WriteLine(e.Message);
            BorrarImagenSiExiste(imagenNueva);
            ndh.EnviarRespuesta(CodigoResultado.OperacionInvalida);
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
            BorrarImagenSiExiste(imagenNueva);
            ndh.EnviarRespuesta(CodigoResultado.ErrorInterno);
        }
    }

    public static void BajaDeModelo(NetworkDataHelper ndh, Usuario usuario, byte[] datos)
    {
        string nombreModelo = Encoding.UTF8.GetString(datos).Trim();

        try
        {
            Modelo modeloEliminado = logicaModelo.EliminarModelo(usuario, nombreModelo);
            BorrarImagenSiExiste(modeloEliminado.Imagen);
            ndh.EnviarRespuesta(CodigoResultado.Ok);
        }
        catch (ModeloNoEncontradoException e)
        {
            Console.WriteLine(e.Message);
            ndh.EnviarRespuesta(CodigoResultado.ModeloNoEncontrado);
        }
        catch (NoAutorizadoException e)
        {
            Console.WriteLine(e.Message);
            ndh.EnviarRespuesta(CodigoResultado.NoAutorizado);
        }
        catch (OperacionInvalidaException e)
        {
            Console.WriteLine(e.Message);
            ndh.EnviarRespuesta(CodigoResultado.OperacionInvalida);
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
            ndh.EnviarRespuesta(CodigoResultado.ErrorInterno);
        }
    }

    public static void ConsultarVehiculo(NetworkDataHelper ndh, Usuario usuario, byte[] datos)
    {
        string nombreModelo = Encoding.UTF8.GetString(datos).Trim();

        try
        {
            DetalleModelo detalle = logicaModelo.ConsultarModelo(nombreModelo);
            Modelo modelo = detalle.Modelo;
            bool tieneImagen = modelo.Imagen != null;

            string datosTexto = string.Join('偵', new[]
            {
                modelo.Nombre,
                modelo.Descripcion,
                modelo.Precio.ToString(CultureInfo.InvariantCulture),
                modelo.FechaDeEntregaPrometida.ToString("o", CultureInfo.InvariantCulture),
                modelo.StockInicial.ToString(),
                detalle.UnidadesReservadas.ToString(),
                detalle.UnidadesDisponibles.ToString(),
                modelo.disponible ? "1" : "0",
                tieneImagen ? "1" : "0"
            });

            ndh.EnviarRespuesta(CodigoResultado.Ok, Encoding.UTF8.GetBytes(datosTexto));

            if (tieneImagen)
                EnviarArchivo(ndh, modelo.Imagen!);
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
            ndh.EnviarRespuesta(CodigoResultado.ModeloNoEncontrado);
        }
    }

    public static void ConsultarReservas(NetworkDataHelper ndh, Usuario usuario, byte[] datos)
    {
        try
        {
            List<Reserva> reservas = logicaReserva.ConsultarReservasDeUsuario(usuario);

            string datosTexto = string.Join('\n', reservas.Select(reserva => string.Join('偵', new[]
            {
                reserva.Id.ToString(),
                reserva.ModeloReservado.Nombre,
                reserva.Estado.ToString(),
                reserva.FechaCreacion.ToString("o", CultureInfo.InvariantCulture),
                reserva.FechaUltimaActualizacion.ToString("o", CultureInfo.InvariantCulture)
            })));

            ndh.EnviarRespuesta(CodigoResultado.Ok, Encoding.UTF8.GetBytes(datosTexto));
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
            ndh.EnviarRespuesta(CodigoResultado.ErrorInterno);
        }
    }

    public static void Historial(NetworkDataHelper ndh, Usuario usuario, byte[] datos)
    {
        try
        {
            List<AccionDeUsuario> acciones = logicaHistorial.ObtenerHistorialDeUsuario(usuario);

            string datosTexto = string.Join('\n', acciones.Select(accion => string.Join('偵', new[]
            {
                accion.Tipo.ToString(),
                accion.Detalle ?? "",
                accion.Fecha.ToString("o", CultureInfo.InvariantCulture)
            })));

            ndh.EnviarRespuesta(CodigoResultado.Ok, Encoding.UTF8.GetBytes(datosTexto));
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
            ndh.EnviarRespuesta(CodigoResultado.ErrorInterno);
        }
    }

    private static string RecibirImagenDeModelo(NetworkDataHelper ndh, string nombreModelo)
    {
        Directory.CreateDirectory(CarpetaImagenes);

        byte[] bufferLargoNombreArchivo = ndh.RecibirMensaje(sizeof(int));
        int largoNombreArchivo = BitConverter.ToInt32(bufferLargoNombreArchivo);
        byte[] datosNombreArchivo = ndh.RecibirMensaje(largoNombreArchivo);

        return RecibirArchivo(ndh, datosNombreArchivo, Path.Combine(CarpetaImagenes, nombreModelo));
    }

    private static void BorrarImagenSiExiste(string? rutaImagen)
    {
        if (rutaImagen != null && File.Exists(rutaImagen))
            File.Delete(rutaImagen);
    }

    public static string RecibirArchivo(NetworkDataHelper ndh, byte[] datosNombreArchivo,
        string? nuevoNombreParaArchivo)
    {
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

    public static void GenerarReserva(NetworkDataHelper ndh, Usuario usuario, byte[] datos)
    {
        string nombreModelo = Encoding.UTF8.GetString(datos).Trim();

        try
        {
            Reserva reserva = logicaReserva.SolicitarReserva(usuario, nombreModelo);
            ndh.EnviarRespuesta(CodigoResultado.Ok, Encoding.UTF8.GetBytes(DescribirReserva(reserva)));
        }
        catch (ModeloNoEncontradoException e)
        {
            Console.WriteLine(e.Message);
            ndh.EnviarRespuesta(CodigoResultado.ModeloNoEncontrado);
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
            ndh.EnviarRespuesta(CodigoResultado.ErrorInterno);
        }
    }

    public static void CancelarReserva(NetworkDataHelper ndh, Usuario usuario, byte[] datos)
    {
        string idReservaString = Encoding.UTF8.GetString(datos).Trim();

        if (!int.TryParse(idReservaString, out int idReserva))
        {
            ndh.EnviarRespuesta(CodigoResultado.OperacionInvalida);
            return;
        }

        try
        {
            Reserva reserva = logicaReserva.CancelarReserva(usuario, idReserva);
            ndh.EnviarRespuesta(CodigoResultado.Ok, Encoding.UTF8.GetBytes(DescribirReserva(reserva)));
        }
        catch (NoAutorizadoException e)
        {
            Console.WriteLine(e.Message);
            ndh.EnviarRespuesta(CodigoResultado.NoAutorizado);
        }
        catch (OperacionInvalidaException e)
        {
            Console.WriteLine(e.Message);
            ndh.EnviarRespuesta(CodigoResultado.OperacionInvalida);
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
            ndh.EnviarRespuesta(CodigoResultado.ErrorInterno);
        }
    }

    public static void BuscarVehiculo(NetworkDataHelper ndh, Usuario usuario, byte[] datos)
    {
        try
        {
            string[] campos = Encoding.UTF8.GetString(datos).Split('偵');
            string texto = campos[0].Trim();
            decimal? precioMinimo =
                decimal.TryParse(campos[1], NumberStyles.Number, CultureInfo.InvariantCulture, out decimal minimo)
                    ? minimo
                    : null;
            decimal? precioMaximo =
                decimal.TryParse(campos[2], NumberStyles.Number, CultureInfo.InvariantCulture, out decimal maximo)
                    ? maximo
                    : null;
            DateTime? fechaLimite =
                DateTime.TryParse(campos[3], CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime fecha)
                    ? fecha
                    : null;

            List<Modelo> modelos = logicaModelo.BuscarModelos(texto, precioMinimo, precioMaximo, fechaLimite);

            string modelosString = string.Join("\n ", modelos.Select(m =>
                $"""
                 {m.Nombre} 
                 {m.Descripcion} 
                 ${m.Precio} 
                 Disponible el: {m.FechaDeEntregaPrometida}
                 ---
                 """
            ));
            ndh.EnviarRespuesta(CodigoResultado.Ok, Encoding.UTF8.GetBytes(modelosString));
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
            ndh.EnviarRespuesta(CodigoResultado.ErrorInterno);
        }
    }

    public static void VerReservas(NetworkDataHelper ndh, Usuario usuario, byte[] datosSinSesion)
    {
        List<Reserva> reservas = logicaReserva.ConsultarReservasDeUsuario(usuario);

        string reservasString = string.Join("\n ", reservas.Select(DescribirReserva));
        ndh.EnviarRespuesta(CodigoResultado.Ok, Encoding.UTF8.GetBytes(reservasString));
    }

    public static void EnviarArchivo(NetworkDataHelper ndh, string rutaArchivo)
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

        Console.WriteLine("Se envió el archivo");
    }

    private static string DescribirReserva(Reserva reserva)
    {
        return $"""
                Reserva #{reserva.Id}
                Modelo: {reserva.ModeloReservado.Nombre}
                Estado: {reserva.Estado}
                Fecha de creación: {reserva.FechaCreacion}
                Última actualización: {reserva.FechaUltimaActualizacion}
                ---
                """;
    }

    public static void RechazarReserva(NetworkDataHelper ndh, Usuario usuario, byte[] datos)
    {
        string idReservaString = Encoding.UTF8.GetString(datos).Trim();

        if (!int.TryParse(idReservaString, out int idReserva))
        {
            ndh.EnviarRespuesta(CodigoResultado.OperacionInvalida);
            return;
        }

        try
        {
            Reserva reserva = logicaReserva.RechazarReserva(usuario, idReserva);
            ndh.EnviarRespuesta(CodigoResultado.Ok, Encoding.UTF8.GetBytes(DescribirReserva(reserva)));
        }
        catch (NoAutorizadoException e)
        {
            Console.WriteLine(e.Message);
            ndh.EnviarRespuesta(CodigoResultado.NoAutorizado);
        }
        catch (OperacionInvalidaException e)
        {
            Console.WriteLine(e.Message);
            ndh.EnviarRespuesta(CodigoResultado.OperacionInvalida);
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
            ndh.EnviarRespuesta(CodigoResultado.ErrorInterno);
        }
    }
}