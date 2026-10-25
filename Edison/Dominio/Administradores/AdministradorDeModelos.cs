using Dominio.Database;
using Dominio.Modelos;
using MySqlConnector;

namespace Dominio.Administradores;

public class AdministradorDeModelos(FabricaDeConexiones fabrica)
{
    public async Task<Modelo> AgregarModelo(Modelo modelo)
    {
        await using MySqlConnection conexion = await fabrica.AbrirConexionAsync();
        await using MySqlCommand comando = conexion.CreateCommand();
        comando.CommandText =
            "INSERT INTO modelos (nombre, nombre_usuario_creador, descripcion, precio, fecha_entrega_prometida, stock_inicial, imagen, disponible) " +
            "VALUES (@nombre, @creador, @descripcion, @precio, @fecha, @stock, @imagen, @disponible)";
        AgregarParametros(comando, modelo);
        await comando.ExecuteNonQueryAsync();

        return modelo;
    }

    public async Task<Modelo?> BorrarModelo(string nombre)
    {
        var modelo = await ObtenerModelo(nombre);
        if (modelo == null) return null;

        await using MySqlConnection conexion = await fabrica.AbrirConexionAsync();
        await using MySqlCommand comando = conexion.CreateCommand();
        comando.CommandText = "DELETE FROM modelos WHERE nombre = @nombre";
        comando.Parameters.AddWithValue("@nombre", nombre);
        await comando.ExecuteNonQueryAsync();
        return modelo;
    }

    public async Task<Modelo> ModificarModelo(Modelo modelo)
    {
        await using MySqlConnection conexion = await fabrica.AbrirConexionAsync();
        await using MySqlCommand comando = conexion.CreateCommand();
        comando.CommandText =
            "UPDATE modelos SET descripcion = @descripcion, precio = @precio, fecha_entrega_prometida = @fecha, " +
            "stock_inicial = @stock, imagen = @imagen, disponible = @disponible WHERE nombre = @nombre";
        AgregarParametros(comando, modelo);

        if (await comando.ExecuteNonQueryAsync() == 0)
            throw new Exception("Modelo no encontrado.");
        return modelo;
    }

    public async Task<List<Modelo>> ObtenerTodosLosModelos()
    {
        return await ConsultarModelos("");
    }

    public async Task<Modelo?> ObtenerModelo(string nombre)
    {
        return (await ConsultarModelos("WHERE nombre = @nombre", nombre)).FirstOrDefault();
    }

    public async Task<List<Modelo>> ObtenerTodosLosModelosDisponibles()
    {
        return await ConsultarModelos("WHERE disponible");
    }

    public List<Modelo> ObtenerTodosLosModelosConTexto(string busqueda, List<Modelo>? modelosYaFiltrados)
    {
        return modelosYaFiltrados.FindAll(m => m.Nombre.Contains(busqueda, StringComparison.OrdinalIgnoreCase)
                                               || m.Descripcion.Contains(busqueda, StringComparison.OrdinalIgnoreCase));
    }

    public List<Modelo> ObtenerTodosLosModelosRangoPrecio(decimal? precioMin, decimal? precioMax,
        List<Modelo>? modelosYaFiltrados)
    {
        return modelosYaFiltrados.FindAll(m =>
            m.Precio >= (precioMin ?? 0) && m.Precio <= (precioMax ?? decimal.MaxValue));
    }

    public List<Modelo> ObtenerTodosLosModelosConFechaDeEntregaAntesDe(DateTime fechaLimite,
        List<Modelo>? modelosYaFiltrados)
    {
        return modelosYaFiltrados.FindAll(m => m.FechaDeEntregaPrometida <= fechaLimite);
    }

    private async Task<List<Modelo>> ConsultarModelos(string condicion, string? nombre = null)
    {
        await using MySqlConnection conexion = await fabrica.AbrirConexionAsync();
        await using MySqlCommand comando = conexion.CreateCommand();
        comando.CommandText = $"SELECT * FROM modelos {condicion} ORDER BY nombre";
        comando.Parameters.AddWithValue("@nombre", nombre);

        await using MySqlDataReader lector = await comando.ExecuteReaderAsync();
        List<Modelo> modelos = new();
        while (await lector.ReadAsync())
            modelos.Add(LeerModelo(lector));
        return modelos;
    }

    internal static Modelo LeerModelo(MySqlDataReader lector)
    {
        return new Modelo
        {
            Nombre = lector.GetString("nombre"),
            UsuarioQueLoCreo = new Usuario { Nombre = lector.GetString("nombre_usuario_creador") },
            Descripcion = lector.GetString("descripcion"),
            Precio = lector.GetDecimal("precio"),
            FechaDeEntregaPrometida = lector.GetDateTime("fecha_entrega_prometida"),
            StockInicial = lector.GetInt32("stock_inicial"),
            Imagen = lector["imagen"] as string,
            disponible = lector.GetBoolean("disponible")
        };
    }

    private static void AgregarParametros(MySqlCommand comando, Modelo modelo)
    {
        comando.Parameters.AddWithValue("@nombre", modelo.Nombre);
        comando.Parameters.AddWithValue("@creador", modelo.UsuarioQueLoCreo.Nombre);
        comando.Parameters.AddWithValue("@descripcion", modelo.Descripcion);
        comando.Parameters.AddWithValue("@precio", modelo.Precio);
        comando.Parameters.AddWithValue("@fecha", modelo.FechaDeEntregaPrometida);
        comando.Parameters.AddWithValue("@stock", modelo.StockInicial);
        comando.Parameters.AddWithValue("@imagen", modelo.Imagen);
        comando.Parameters.AddWithValue("@disponible", modelo.disponible);
    }
}