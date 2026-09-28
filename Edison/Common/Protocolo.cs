namespace Common;

public class Protocolo
{
    public const int LargoComando = 2;
    public const int MaxLargoParteArchivo = 1024;
    public const int LargoDeLargoArchivo = sizeof(long);

    public static long CalcularCantidadDePartes(long largoArchivo)
    {
        long numPartes = largoArchivo / MaxLargoParteArchivo;
        return numPartes * MaxLargoParteArchivo == largoArchivo ? numPartes : numPartes + 1;
    }
}

public enum Comando
{
    Salir,
    Registrar,
    IniciarSesion,
    AltaDeModelo,
    ModificarModelo,
    BajaDeModelo,
    GenerarReserva,
    CancelarReserva,
    VerReservas,
    BuscarVehiculo,
    Historial,
    ConsultarVehiculo,
    RechazarReserva,
    CerrarSesion,
    DescargarImagen,
    CargarDatosDePrueba = 99
}

public enum CodigoResultado
{
    Ok,
    UsuarioExistente,
    CredencialesInvalidas,
    SesionInvalida,
    ModeloExistente,
    ModeloNoEncontrado,
    NoAutorizado,
    OperacionInvalida,
    ErrorInterno
}