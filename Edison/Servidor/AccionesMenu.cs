using System.Globalization;
using System.Linq;
using System.Text;
using Common;
using Dominio.Administradores;
using Dominio.Database;
using Dominio.Excepciones;
using Dominio.Modelos;
using Dominio.Servicios;

namespace Servidor;

class AccionesMenu
{
    private const string CarpetaImagenes = "Imagenes";

    private static FabricaDeConexiones fabricaDeConexiones = new FabricaDeConexiones(new SettingsManager());
    private static AdministradorDeUsuarios administradorDeUsuarios = new AdministradorDeUsuarios(fabricaDeConexiones);
    private static AdministradorSesion administradorSesion = new AdministradorSesion(fabricaDeConexiones);
    private static AdministradorDeAccionesDeUsuario administradorHistorial = new AdministradorDeAccionesDeUsuario(fabricaDeConexiones);
    private static AdministradorDeModelos administradorDeModelos = new AdministradorDeModelos(fabricaDeConexiones);
    private static AdministradorDeReservas administradorDeReservas = new AdministradorDeReservas(fabricaDeConexiones);
    private static readonly SemaphoreSlim lockModelosYReservas = new(1, 1);
    private static LogicaUsuario logicaUsuario = new LogicaUsuario(administradorDeUsuarios);
    private static LogicaHistorial logicaHistorial = new LogicaHistorial(administradorHistorial);

    private static LogicaModelo logicaModelo = new LogicaModelo(administradorDeModelos, administradorDeReservas,
        logicaHistorial, lockModelosYReservas);

    internal static LogicaReserva logicaReserva = new LogicaReserva(administradorDeReservas, administradorDeModelos,
        logicaHistorial, lockModelosYReservas);

    internal static LogicaSesion logicaSesion = new LogicaSesion(administradorSesion, logicaUsuario, logicaHistorial);

    private static readonly object lockConsolaReservas = new();
    private static readonly HashSet<int> reservasEnEspera = new();

    static AccionesMenu()
    {
        logicaReserva.EstadoReservaCambiado += MostrarCambioDeReserva;
    }

    private static void MostrarCambioDeReserva(Reserva reserva, EstadoReserva estado)
    {
        lock (lockConsolaReservas)
        {
            if (estado == EstadoReserva.Pendiente)
            {
                Console.Write(
                    $"Reserva #{reserva.Id} de {reserva.UsuarioQueReservo.Nombre} para el modelo {reserva.ModeloReservado.Nombre}: Pendiente");
                reservasEnEspera.Add(reserva.Id);
                _ = MostrarEsperaDeReservaAsync(reserva);
            }
            else if (reservasEnEspera.Remove(reserva.Id))
            {
                Console.WriteLine($" {estado}");
            }
            else
            {
                Console.WriteLine(
                    $"Reserva #{reserva.Id} de {reserva.UsuarioQueReservo.Nombre} para el modelo {reserva.ModeloReservado.Nombre}: {estado}");
            }
        }
    }

    private static async Task MostrarEsperaDeReservaAsync(Reserva reserva)
    {
        while (true)
        {
            await Task.Delay(1000);
            lock (lockConsolaReservas)
            {
                if (!reservasEnEspera.Contains(reserva.Id))
                    return;
                Console.Write(".");
            }
        }
    }

    public static async Task RegistrarAsync(NetworkDataHelper ndh, byte[] datos)
    {
        string datosString = Encoding.UTF8.GetString(datos);
        string[] usuarioYContrasena = datosString.Split('偵');
        string nombreDeUsuario = usuarioYContrasena[0].Trim();
        string contrasena = usuarioYContrasena[1];

        Usuario usuario = new Usuario
        {
            Nombre = nombreDeUsuario,
            Contrasena = contrasena
        };

        try
        {
            usuario = await logicaUsuario.CrearCuenta(usuario);
            Sesion sesion = await logicaSesion.IniciarSesion(usuario);
            await ndh.EnviarRespuestaAsync(CodigoResultado.Ok, BitConverter.GetBytes(sesion.Id));
        }
        catch (UsuarioExistenteException e)
        {
            Console.WriteLine(e.Message);
            await ndh.EnviarRespuestaAsync(CodigoResultado.UsuarioExistente);
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
            await ndh.EnviarRespuestaAsync(CodigoResultado.ErrorInterno);
        }
    }

    public static async Task IniciarSesionAsync(NetworkDataHelper ndh, byte[] datos)
    {
        string datosString = Encoding.UTF8.GetString(datos);
        string[] usuarioYContrasena = datosString.Split('偵');
        string nombreUsuario = usuarioYContrasena[0].Trim();
        string contrasena = usuarioYContrasena[1];

        try
        {
            Usuario usuario = new Usuario
            {
                Nombre = nombreUsuario,
                Contrasena = contrasena
            };
            Sesion sesion = await logicaSesion.IniciarSesion(usuario);
            await ndh.EnviarRespuestaAsync(CodigoResultado.Ok, BitConverter.GetBytes(sesion.Id));
        }
        catch (CredencialesInvalidasException e)
        {
            Console.WriteLine(e.Message);
            await ndh.EnviarRespuestaAsync(CodigoResultado.CredencialesInvalidas);
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
            await ndh.EnviarRespuestaAsync(CodigoResultado.ErrorInterno);
        }
    }

    public static async Task CerrarSesionAsync(NetworkDataHelper ndh, int idSesion)
    {
        try
        {
            await logicaSesion.CerrarSesion(idSesion);
            await ndh.EnviarRespuestaAsync(CodigoResultado.Ok);
        }
        catch (SesionInvalidaException e)
        {
            Console.WriteLine(e.Message);
            await ndh.EnviarRespuestaAsync(CodigoResultado.SesionInvalida);
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
            await ndh.EnviarRespuestaAsync(CodigoResultado.ErrorInterno);
        }
    }

    public static async Task AltaDeModeloAsync(NetworkDataHelper ndh, Usuario usuario, byte[] datos)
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
                imagenGuardada = await RecibirImagenDeModeloAsync(ndh, nombre);
            }
            catch (Exception e)
            {
                Console.WriteLine(e.Message);
                await ndh.EnviarRespuestaAsync(CodigoResultado.ErrorInterno);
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

            await logicaModelo.AgregarModelo(usuario, modelo);
            await ndh.EnviarRespuestaAsync(CodigoResultado.Ok);
        }
        catch (ModeloExistenteException e)
        {
            Console.WriteLine(e.Message);
            BorrarImagenSiExiste(imagenGuardada);
            await ndh.EnviarRespuestaAsync(CodigoResultado.ModeloExistente);
        }
        catch (OperacionInvalidaException e)
        {
            Console.WriteLine(e.Message);
            BorrarImagenSiExiste(imagenGuardada);
            await ndh.EnviarRespuestaAsync(CodigoResultado.OperacionInvalida);
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
            BorrarImagenSiExiste(imagenGuardada);
            await ndh.EnviarRespuestaAsync(CodigoResultado.ErrorInterno);
        }
    }

    public static async Task ModificarModeloAsync(NetworkDataHelper ndh, Usuario usuario, byte[] datos)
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
            imagenAnterior = (await logicaModelo.ConsultarModelo(nombre)).Modelo.Imagen;
        }
        catch (Exception)
        {
        }

        string? imagenNueva = null;
        if (reemplazaImagen)
        {
            try
            {
                imagenNueva = await RecibirImagenDeModeloAsync(ndh, nombre);
            }
            catch (Exception e)
            {
                Console.WriteLine(e.Message);
                await ndh.EnviarRespuestaAsync(CodigoResultado.ErrorInterno);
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

            await logicaModelo.ModificarModelo(usuario, modeloModificado);

            if (reemplazaImagen && imagenAnterior != null && imagenAnterior != imagenNueva)
                BorrarImagenSiExiste(imagenAnterior);

            await ndh.EnviarRespuestaAsync(CodigoResultado.Ok);
        }
        catch (ModeloNoEncontradoException e)
        {
            Console.WriteLine(e.Message);
            BorrarImagenSiExiste(imagenNueva);
            await ndh.EnviarRespuestaAsync(CodigoResultado.ModeloNoEncontrado);
        }
        catch (NoAutorizadoException e)
        {
            Console.WriteLine(e.Message);
            BorrarImagenSiExiste(imagenNueva);
            await ndh.EnviarRespuestaAsync(CodigoResultado.NoAutorizado);
        }
        catch (OperacionInvalidaException e)
        {
            Console.WriteLine(e.Message);
            BorrarImagenSiExiste(imagenNueva);
            await ndh.EnviarRespuestaAsync(CodigoResultado.OperacionInvalida);
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
            BorrarImagenSiExiste(imagenNueva);
            await ndh.EnviarRespuestaAsync(CodigoResultado.ErrorInterno);
        }
    }

    public static async Task BajaDeModeloAsync(NetworkDataHelper ndh, Usuario usuario, byte[] datos)
    {
        string nombreModelo = Encoding.UTF8.GetString(datos).Trim();

        try
        {
            Modelo modeloEliminado = await logicaModelo.EliminarModelo(usuario, nombreModelo);
            BorrarImagenSiExiste(modeloEliminado.Imagen);
            await ndh.EnviarRespuestaAsync(CodigoResultado.Ok);
        }
        catch (ModeloNoEncontradoException e)
        {
            Console.WriteLine(e.Message);
            await ndh.EnviarRespuestaAsync(CodigoResultado.ModeloNoEncontrado);
        }
        catch (NoAutorizadoException e)
        {
            Console.WriteLine(e.Message);
            await ndh.EnviarRespuestaAsync(CodigoResultado.NoAutorizado);
        }
        catch (OperacionInvalidaException e)
        {
            Console.WriteLine(e.Message);
            await ndh.EnviarRespuestaAsync(CodigoResultado.OperacionInvalida);
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
            await ndh.EnviarRespuestaAsync(CodigoResultado.ErrorInterno);
        }
    }

    public static async Task ConsultarVehiculoAsync(NetworkDataHelper ndh, Usuario usuario, byte[] datos)
    {
        string nombreModelo = Encoding.UTF8.GetString(datos).Trim();

        DetalleModelo detalle;
        try
        {
            detalle = await logicaModelo.ConsultarModelo(nombreModelo);
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
            await ndh.EnviarRespuestaAsync(CodigoResultado.ModeloNoEncontrado);
            return;
        }

        Modelo modelo = detalle.Modelo;
        bool tieneImagen = modelo.Imagen != null && File.Exists(modelo.Imagen);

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

        await ndh.EnviarRespuestaAsync(CodigoResultado.Ok, Encoding.UTF8.GetBytes(datosTexto));
    }

    public static async Task DescargarImagenAsync(NetworkDataHelper ndh, Usuario usuario, byte[] datos)
    {
        string nombreModelo = Encoding.UTF8.GetString(datos).Trim();

        string? rutaImagen;
        try
        {
            rutaImagen = (await logicaModelo.ConsultarModelo(nombreModelo)).Modelo.Imagen;
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
            await ndh.EnviarRespuestaAsync(CodigoResultado.ModeloNoEncontrado);
            return;
        }

        if (rutaImagen == null || !File.Exists(rutaImagen))
        {
            await ndh.EnviarRespuestaAsync(CodigoResultado.OperacionInvalida);
            return;
        }

        await ndh.EnviarRespuestaAsync(CodigoResultado.Ok);
        await EnviarArchivoAsync(ndh, rutaImagen);
    }

    public static async Task HistorialAsync(NetworkDataHelper ndh, Usuario usuario, byte[] datos)
    {
        try
        {
            List<AccionDeUsuario> acciones = await logicaHistorial.ObtenerHistorialDeUsuario(usuario);

            string datosTexto = string.Join('\n', acciones.Select(accion => string.Join('偵', new[]
            {
                accion.Tipo.ToString(),
                accion.Detalle ?? "",
                accion.Fecha.ToString("o", CultureInfo.InvariantCulture)
            })));

            await ndh.EnviarRespuestaAsync(CodigoResultado.Ok, Encoding.UTF8.GetBytes(datosTexto));
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
            await ndh.EnviarRespuestaAsync(CodigoResultado.ErrorInterno);
        }
    }

    private static async Task<string> RecibirImagenDeModeloAsync(NetworkDataHelper ndh, string nombreModelo)
    {
        Directory.CreateDirectory(CarpetaImagenes);

        byte[] bufferLargoNombreArchivo = await ndh.RecibirMensajeAsync(sizeof(int));
        int largoNombreArchivo = BitConverter.ToInt32(bufferLargoNombreArchivo);
        byte[] datosNombreArchivo = await ndh.RecibirMensajeAsync(largoNombreArchivo);

        string nombreSeguro = string.Concat(nombreModelo.Split(Path.GetInvalidFileNameChars()));
        return await RecibirArchivoAsync(ndh, datosNombreArchivo,
            Path.Combine(CarpetaImagenes, $"{nombreSeguro}_{Guid.NewGuid():N}"));
    }

    private static string? CopiarImagenDePrueba(string archivo, string nombreModelo)
    {
        string origen = Path.Combine(AppContext.BaseDirectory, CarpetaImagenesDePrueba, archivo);
        if (!File.Exists(origen))
        {
            Console.WriteLine($"No se encontró la imagen de prueba {origen}, el modelo queda sin imagen.");
            return null;
        }

        Directory.CreateDirectory(CarpetaImagenes);
        string destino = Path.Combine(CarpetaImagenes, nombreModelo + Path.GetExtension(archivo));
        File.Copy(origen, destino, true);
        return destino;
    }

    private static void BorrarImagenSiExiste(string? rutaImagen)
    {
        if (rutaImagen != null && File.Exists(rutaImagen))
            File.Delete(rutaImagen);
    }

    public static async Task<string> RecibirArchivoAsync(NetworkDataHelper ndh, byte[] datosNombreArchivo,
        string? nuevoNombreParaArchivo)
    {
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

    public static async Task GenerarReservaAsync(NetworkDataHelper ndh, Usuario usuario, byte[] datos)
    {
        string nombreModelo = Encoding.UTF8.GetString(datos).Trim();

        try
        {
            Reserva reserva = await logicaReserva.SolicitarReserva(usuario, nombreModelo);
            await ndh.EnviarRespuestaAsync(CodigoResultado.Ok, Encoding.UTF8.GetBytes(DescribirReserva(reserva)));
        }
        catch (ModeloNoEncontradoException e)
        {
            Console.WriteLine(e.Message);
            await ndh.EnviarRespuestaAsync(CodigoResultado.ModeloNoEncontrado);
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
            await ndh.EnviarRespuestaAsync(CodigoResultado.ErrorInterno);
        }
    }

    public static async Task CancelarReservaAsync(NetworkDataHelper ndh, Usuario usuario, byte[] datos)
    {
        string idReservaString = Encoding.UTF8.GetString(datos).Trim();

        if (!int.TryParse(idReservaString, out int idReserva))
        {
            await ndh.EnviarRespuestaAsync(CodigoResultado.OperacionInvalida);
            return;
        }

        try
        {
            Reserva reserva = await logicaReserva.CancelarReserva(usuario, idReserva);
            await ndh.EnviarRespuestaAsync(CodigoResultado.Ok, Encoding.UTF8.GetBytes(DescribirReserva(reserva)));
        }
        catch (NoAutorizadoException e)
        {
            Console.WriteLine(e.Message);
            await ndh.EnviarRespuestaAsync(CodigoResultado.NoAutorizado);
        }
        catch (OperacionInvalidaException e)
        {
            Console.WriteLine(e.Message);
            await ndh.EnviarRespuestaAsync(CodigoResultado.OperacionInvalida);
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
            await ndh.EnviarRespuestaAsync(CodigoResultado.ErrorInterno);
        }
    }

    public static async Task BuscarVehiculoAsync(NetworkDataHelper ndh, Usuario usuario, byte[] datos)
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

            List<Modelo> modelos = await logicaModelo.BuscarModelos(texto, precioMinimo, precioMaximo, fechaLimite);

            string modelosString = string.Join("\n ", await Task.WhenAll(modelos.Select(async m =>
                $"""
                 {m.Nombre} 
                 {m.Descripcion} 
                 ${m.Precio} 
                 Disponible el: {m.FechaDeEntregaPrometida}
                 Stock: {m.StockInicial - (await administradorDeReservas.ObtenerReservasActivasDeModelo(m.Nombre)).Count}
                 ---
                 """
            )));
            await ndh.EnviarRespuestaAsync(CodigoResultado.Ok, Encoding.UTF8.GetBytes(modelosString));
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
            await ndh.EnviarRespuestaAsync(CodigoResultado.ErrorInterno);
        }
    }

    public static async Task VerReservasAsync(NetworkDataHelper ndh, Usuario usuario, byte[] datosSinSesion)
    {
        try
        {
            List<Reserva> reservas = await logicaReserva.ConsultarReservasDeUsuario(usuario);

            string reservasString = string.Join("\n ", reservas.Select(DescribirReserva));
            await ndh.EnviarRespuestaAsync(CodigoResultado.Ok, Encoding.UTF8.GetBytes(reservasString));
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
            await ndh.EnviarRespuestaAsync(CodigoResultado.ErrorInterno);
        }
    }

    public static async Task EnviarArchivoAsync(NetworkDataHelper ndh, string rutaArchivo)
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

    public static async Task RechazarReservaAsync(NetworkDataHelper ndh, Usuario usuario, byte[] datos)
    {
        string idReservaString = Encoding.UTF8.GetString(datos).Trim();

        if (!int.TryParse(idReservaString, out int idReserva))
        {
            await ndh.EnviarRespuestaAsync(CodigoResultado.OperacionInvalida);
            return;
        }

        try
        {
            Reserva reserva = await logicaReserva.RechazarReserva(usuario, idReserva);
            await ndh.EnviarRespuestaAsync(CodigoResultado.Ok, Encoding.UTF8.GetBytes(DescribirReserva(reserva)));
        }
        catch (NoAutorizadoException e)
        {
            Console.WriteLine(e.Message);
            await ndh.EnviarRespuestaAsync(CodigoResultado.NoAutorizado);
        }
        catch (OperacionInvalidaException e)
        {
            Console.WriteLine(e.Message);
            await ndh.EnviarRespuestaAsync(CodigoResultado.OperacionInvalida);
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
            await ndh.EnviarRespuestaAsync(CodigoResultado.ErrorInterno);
        }
    }

    private const string CarpetaImagenesDePrueba = "Imagenes de prueba";

    public static async Task CargarDatosDePruebaAsync(NetworkDataHelper ndh)
    {
        if (await administradorDeUsuarios.ObtenerUsuario("AliceRabbit") != null)
        {
            await ndh.EnviarRespuestaAsync(CodigoResultado.OperacionInvalida);
            return;
        }

        try
        {
            Console.WriteLine("Generando datos de prueba...");

            Usuario usuario = new Usuario
            {
                Nombre = "AliceRabbit",
                Contrasena = "3PowderedDelta"
            };
            Usuario usuario2 = new Usuario
            {
                Nombre = "Luca",
                Contrasena = "GreatGonzales"
            };
            Usuario usuario3 = new Usuario
            {
                Nombre = "Maruzensky",
                Contrasena = "supercar"
            };
            Usuario usuario4 = new Usuario
            {
                Nombre = "admin",
                Contrasena = "admin"
            };
            await administradorDeUsuarios.AgregarUsuario(usuario);
            await administradorDeUsuarios.AgregarUsuario(usuario2);
            await administradorDeUsuarios.AgregarUsuario(usuario3);
            await administradorDeUsuarios.AgregarUsuario(usuario4);

            Modelo modelo1 = new Modelo
            {
                Nombre = "Toyota Corolla",
                UsuarioQueLoCreo = usuario,
                Descripcion = "Toyota Corolla híbrido, modelo 2025, excelente rendimiento y bajo consumo.",
                Precio = 28500m,
                FechaDeEntregaPrometida = new DateTime(2026, 10, 15),
                StockInicial = 5,
                Imagen = CopiarImagenDePrueba("Toyota Corolla.webp", "Toyota Corolla"),
                disponible = true
            };

            Modelo modelo2 = new Modelo
            {
                Nombre = "Turbo Ship",
                UsuarioQueLoCreo = usuario2,
                Descripcion = "Hijo de Mama Mia y Mishipman con 13 corridas, 12 clásicos 5 ganadas y una en segundo.",
                Precio = 3989406,
                FechaDeEntregaPrometida = new DateTime(2026, 11, 1),
                StockInicial = 3,
                Imagen = CopiarImagenDePrueba("Turbo Ship.jpg", "Turbo Ship"),
                disponible = true
            };

            Modelo modelo3 = new Modelo
            {
                Nombre = "Uno azul",
                UsuarioQueLoCreo = usuario3,
                Descripcion = "Vehículo azul con cuatro ruedas.",
                Precio = 45000m,
                FechaDeEntregaPrometida = new DateTime(2026, 10, 20),
                StockInicial = 4,
                Imagen = CopiarImagenDePrueba("Uno azul.png", "Uno azul"),
                disponible = true
            };

            Modelo modelo4 = new Modelo
            {
                Nombre = "Volkswagen Golf",
                UsuarioQueLoCreo = usuario,
                Descripcion = "Volkswagen Golf compacto, cómodo y práctico para uso urbano.",
                Precio = 32000m,
                FechaDeEntregaPrometida = new DateTime(2026, 10, 5),
                StockInicial = 6,
                disponible = true
            };

            Modelo modelo5 = new Modelo
            {
                Nombre = "Cangemovil",
                UsuarioQueLoCreo = usuario2,
                Descripcion = "Un vehículo en forma de Cangreburger que está construido con capas de ingredientes como una Cangreburger verdadera. Don Cangrejo lo usa para sus promociones.",
                Precio = 58000m,
                FechaDeEntregaPrometida = new DateTime(2026, 12, 10),
                StockInicial = 2,
                Imagen = CopiarImagenDePrueba("Cangemovil.webp", "Cangemovil"),
                disponible = true
            };

            Modelo modelo6 = new Modelo
            {
                Nombre = "Nissan Leaf",
                UsuarioQueLoCreo = usuario3,
                Descripcion = "Vehículo eléctrico compacto, ideal para ciudad y trayectos diarios.",
                Precio = 30000m,
                FechaDeEntregaPrometida = new DateTime(2026, 10, 30),
                StockInicial = 5,
                Imagen = CopiarImagenDePrueba("Nissan Leaf.webp", "Nissan Leaf"),
                disponible = true
            };

            Modelo modelo7 = new Modelo
            {
                Nombre = "BMW M3",
                UsuarioQueLoCreo = usuario,
                Descripcion = "Sedán deportivo de alto rendimiento con equipamiento premium.",
                Precio = 75000m,
                FechaDeEntregaPrometida = new DateTime(2027, 1, 15),
                StockInicial = 2,
                disponible = true
            };

            Modelo modelo8 = new Modelo
            {
                Nombre = "Fiat 500",
                UsuarioQueLoCreo = usuario2,
                Descripcion = "Vehículo compacto y económico, ideal para desplazamientos urbanos.",
                Precio = 18000m,
                FechaDeEntregaPrometida = new DateTime(2026, 9, 30),
                StockInicial = 8,
                Imagen = CopiarImagenDePrueba("Fiat 500.jpg", "Fiat 500"),
                disponible = true
            };

            Modelo modelo9 = new Modelo
            {
                Nombre = "Porsche 911",
                UsuarioQueLoCreo = usuario3,
                Descripcion = "Deportivo de alta gama con excelentes prestaciones y diseño icónico.",
                Precio = 120000m,
                FechaDeEntregaPrometida = new DateTime(2027, 2, 20),
                StockInicial = 1,
                disponible = true
            };

            Modelo modelo10 = new Modelo
            {
                Nombre = "Renault Zoe",
                UsuarioQueLoCreo = usuario,
                Descripcion = "Vehículo eléctrico compacto, eficiente y económico.",
                Precio = 27000m,
                FechaDeEntregaPrometida = new DateTime(2026, 11, 15),
                StockInicial = 4,
                Imagen = CopiarImagenDePrueba("Renault Zoe.jpg", "Renault Zoe"),
                disponible = false
            };
            Modelo modelo11 = new Modelo
            {
                Nombre = "Lamborghini Countach LP5000 QV",
                UsuarioQueLoCreo = usuario3,
                Descripcion =
                    "Lamborghini Countach LP5000 QV, superdeportivo italiano con motor V12 de 5.2 litros y cuatro válvulas por cilindro.",
                Precio = 350000m,
                FechaDeEntregaPrometida = new DateTime(2027, 3, 15),
                StockInicial = 1,
                Imagen = CopiarImagenDePrueba("Lamborghini Countach LP5000 QV.jpeg", "Lamborghini Countach LP5000 QV"),
                disponible = true
            };
            await administradorDeModelos.AgregarModelo(modelo1);
            await administradorDeModelos.AgregarModelo(modelo2);
            await administradorDeModelos.AgregarModelo(modelo3);
            await administradorDeModelos.AgregarModelo(modelo4);
            await administradorDeModelos.AgregarModelo(modelo5);
            await administradorDeModelos.AgregarModelo(modelo6);
            await administradorDeModelos.AgregarModelo(modelo7);
            await administradorDeModelos.AgregarModelo(modelo8);
            await administradorDeModelos.AgregarModelo(modelo9);
            await administradorDeModelos.AgregarModelo(modelo10);
            await administradorDeModelos.AgregarModelo(modelo11);

            Reserva reserva1 = new Reserva
            {
                UsuarioQueReservo = usuario2, 
                ModeloReservado = modelo1,  
                FechaCreacion = new DateTime(2026, 9, 15, 10, 30, 0),
                FechaUltimaActualizacion = new DateTime(2026, 9, 15, 10, 30, 0),
                Estado = EstadoReserva.Pendiente
            };

            Reserva reserva2 = new Reserva
            {
                UsuarioQueReservo = usuario3,
                ModeloReservado = modelo2,  
                FechaCreacion = new DateTime(2026, 9, 14, 14, 15, 0),
                FechaUltimaActualizacion = new DateTime(2026, 9, 16, 9, 20, 0),
                Estado = EstadoReserva.Confirmada
            };

            Reserva reserva3 = new Reserva
            {
                UsuarioQueReservo = usuario, 
                ModeloReservado = modelo5,   
                FechaCreacion = new DateTime(2026, 9, 10, 16, 45, 0),
                FechaUltimaActualizacion = new DateTime(2026, 9, 12, 11, 10, 0),
                Estado = EstadoReserva.Rechazada
            };

            Reserva reserva4 = new Reserva
            {
                UsuarioQueReservo = usuario2,
                ModeloReservado = modelo3,  
                FechaCreacion = new DateTime(2026, 9, 8, 12, 0, 0),
                FechaUltimaActualizacion = new DateTime(2026, 9, 9, 18, 30, 0),
                Estado = EstadoReserva.Cancelada
            };

            Reserva reserva5 = new Reserva
            {
                UsuarioQueReservo = usuario3,
                ModeloReservado = modelo11,
                FechaCreacion = new DateTime(2026, 9, 17, 20, 15, 0),
                FechaUltimaActualizacion = new DateTime(2026, 9, 17, 20, 15, 0),
                Estado = EstadoReserva.Pendiente
            };

            await administradorDeReservas.AgregarReserva(reserva1);
            await administradorDeReservas.AgregarReserva(reserva2);
            await administradorDeReservas.AgregarReserva(reserva3);
            await administradorDeReservas.AgregarReserva(reserva4);
            await administradorDeReservas.AgregarReserva(reserva5);

            logicaReserva.ProcesarEnSegundoPlano(reserva1);
            logicaReserva.ProcesarEnSegundoPlano(reserva5);

            foreach (Modelo modelo in await administradorDeModelos.ObtenerTodosLosModelos())
            {
                modelo.disponible = modelo.StockInicial >
                                    (await administradorDeReservas.ObtenerReservasActivasDeModelo(modelo.Nombre)).Count;
                await administradorDeModelos.ModificarModelo(modelo);
            }

            await ndh.EnviarRespuestaAsync(CodigoResultado.Ok, "datos cargados correctamente."u8.ToArray());
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
            await ndh.EnviarRespuestaAsync(CodigoResultado.ErrorInterno);
        }
    }
}