using System.Globalization;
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
    private static LogicaUsuario logicaUsuario = new LogicaUsuario(administradorDeUsuarios);
    private static LogicaHistorial logicaHistorial = new LogicaHistorial(administradorHistorial);

    private static LogicaModelo logicaModelo =
        new LogicaModelo(administradorDeModelos, administradorDeReservas, logicaHistorial);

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
        List<Modelo> modelos = administradorDeModelos.ObtenerTodosLosModelosDisponibles().ToList();

        string modelosString = string.Join("\n ", modelos.Select(m =>
            $"""
             {m.Nombre} 
             {m.Descripcion} 
             ${m.Precio} 
             Disponible el: {m.FechaDeEntregaPrometida}
             ---
             """
        ));
        byte[] bufferModelos = Encoding.UTF8.GetBytes(modelosString);
        ndh.EnviarRespuesta(CodigoResultado.Ok, bufferModelos);

        byte[] bufferLargoNombreModelo = ndh.RecibirMensaje(sizeof(int));
        int largoNombreModelo = BitConverter.ToInt32(bufferLargoNombreModelo);
        byte[] bufferNombreModelo = ndh.RecibirMensaje(largoNombreModelo);
        string nombreModelo = Encoding.UTF8.GetString(bufferNombreModelo);
        if (nombreModelo == "F")
        {
            Console.WriteLine($"Pidio filtro");
                
            byte[] bufferLargoOpciones = ndh.RecibirMensaje(sizeof(int));
            int largoOpciones = BitConverter.ToInt32(bufferLargoOpciones);
            byte[] bufferOpciones = ndh.RecibirMensaje(largoOpciones);
            string opciones = Encoding.UTF8.GetString(bufferOpciones);
            Array opcionesSeleccionadas = opciones.Split(',');

            List<Modelo> listaModelos = administradorDeModelos.ObtenerTodosLosModelosDisponibles();
            if (Array.IndexOf(opcionesSeleccionadas, "1") > 0)
            {
                listaModelos = administradorDeModelos.ObtenerTodosLosModelosConTexto("a", listaModelos);
            }

            if (Array.IndexOf(opcionesSeleccionadas, "2") > 0)
            {
                listaModelos = administradorDeModelos.ObtenerTodosLosModelosRangoPrecio(0,0, listaModelos);
            }

            if (Array.IndexOf(opcionesSeleccionadas, "3") > 0)
            {
                listaModelos = administradorDeModelos.ObtenerTodosLosModelosConFechaDeEntregaAntesDe(new DateTime(), listaModelos);
            }

        }

        Modelo? modelo = administradorDeModelos.ObtenerModelo(nombreModelo);
        if (modelo is not null)
        {
            string datosModeloCompleto = $"""
                                          {modelo.Nombre}
                                          {modelo.Descripcion}
                                          ${modelo.Precio}
                                          Stock: {modelo.StockInicial}
                                          Disponible el: {modelo.FechaDeEntregaPrometida}
                                          """;
            //Enviar mensaje
        }
        else
        {
            ndh.EnviarRespuesta(CodigoResultado.ModeloNoEncontrado);
        }
    }
}