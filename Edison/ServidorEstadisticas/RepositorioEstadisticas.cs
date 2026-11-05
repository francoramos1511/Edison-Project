using Dominio.Database;
using MySqlConnector;
using ServidorEstadisticas.Modelos;

namespace ServidorEstadisticas;

public class RepositorioEstadisticas(FabricaDeConexiones fabrica)
{
    // Devuelve la fila ya actualizada (o null si el evento era un duplicado y no se toco nada),
    // para que quien llama pueda publicarla en vivo sin tener que volver a consultar la base.
    public async Task<EstadisticaModelo?> RegistrarReservaConfirmadaAsync(Guid eventoId, string modelo)
    {
        await using MySqlConnection conexion = await fabrica.AbrirConexionAsync();
        await using MySqlTransaction transaccion = await conexion.BeginTransactionAsync();

        if (!await EsEventoNuevoAsync(conexion, transaccion, eventoId, "reserva.confirmada"))
        {
            await transaccion.CommitAsync();
            return null;
        }

        await using (MySqlCommand comando = conexion.CreateCommand())
        {
            comando.Transaction = transaccion;
            comando.CommandText =
                "INSERT INTO estadisticas_modelo (modelo, cantidad_reservas_confirmadas) " +
                "VALUES (@modelo, 1) " +
                "ON DUPLICATE KEY UPDATE cantidad_reservas_confirmadas = cantidad_reservas_confirmadas + 1";
            comando.Parameters.AddWithValue("@modelo", modelo);
            await comando.ExecuteNonQueryAsync();
        }

        EstadisticaModelo actualizado = await LeerFilaAsync(conexion, transaccion, modelo);
        await transaccion.CommitAsync();
        return actualizado;
    }

    public async Task<EstadisticaModelo?> RegistrarVentaAsync(Guid eventoId, string modelo, decimal importe)
    {
        await using MySqlConnection conexion = await fabrica.AbrirConexionAsync();
        await using MySqlTransaction transaccion = await conexion.BeginTransactionAsync();

        if (!await EsEventoNuevoAsync(conexion, transaccion, eventoId, "venta.registrada"))
        {
            await transaccion.CommitAsync();
            return null;
        }

        await using (MySqlCommand comando = conexion.CreateCommand())
        {
            comando.Transaction = transaccion;
            comando.CommandText =
                "INSERT INTO estadisticas_modelo (modelo, cantidad_ventas_acreditadas, total_facturado) " +
                "VALUES (@modelo, 1, @importe) " +
                "ON DUPLICATE KEY UPDATE cantidad_ventas_acreditadas = cantidad_ventas_acreditadas + 1, " +
                "total_facturado = total_facturado + @importe";
            comando.Parameters.AddWithValue("@modelo", modelo);
            comando.Parameters.AddWithValue("@importe", importe);
            await comando.ExecuteNonQueryAsync();
        }

        EstadisticaModelo actualizado = await LeerFilaAsync(conexion, transaccion, modelo);
        await transaccion.CommitAsync();
        return actualizado;
    }

    // La fila recien se inserto/actualizo en esta misma transaccion, asi que siempre existe.
    private static async Task<EstadisticaModelo> LeerFilaAsync(
        MySqlConnection conexion, MySqlTransaction transaccion, string modelo)
    {
        await using MySqlCommand comando = conexion.CreateCommand();
        comando.Transaction = transaccion;
        comando.CommandText = "SELECT * FROM estadisticas_modelo WHERE modelo = @modelo";
        comando.Parameters.AddWithValue("@modelo", modelo);

        await using MySqlDataReader lector = await comando.ExecuteReaderAsync();
        await lector.ReadAsync();
        return LeerEstadisticaModelo(lector);
    }

    public async Task<EstadisticaModelo?> ObtenerPorModeloAsync(string modelo)
    {
        await using MySqlConnection conexion = await fabrica.AbrirConexionAsync();
        await using MySqlCommand comando = conexion.CreateCommand();
        comando.CommandText = "SELECT * FROM estadisticas_modelo WHERE modelo = @modelo";
        comando.Parameters.AddWithValue("@modelo", modelo);

        await using MySqlDataReader lector = await comando.ExecuteReaderAsync();
        if (!await lector.ReadAsync())
            return null;

        return LeerEstadisticaModelo(lector);
    }

    public async Task<EstadisticasGenerales> ObtenerGeneralesAsync()
    {
        await using MySqlConnection conexion = await fabrica.AbrirConexionAsync();
        await using MySqlCommand comando = conexion.CreateCommand();
        comando.CommandText = "SELECT * FROM estadisticas_modelo ORDER BY cantidad_ventas_acreditadas DESC";

        await using MySqlDataReader lector = await comando.ExecuteReaderAsync();
        List<EstadisticaModelo> ranking = new();
        while (await lector.ReadAsync())
            ranking.Add(LeerEstadisticaModelo(lector));

        return new EstadisticasGenerales
        {
            CantidadTotalVentas = ranking.Sum(m => m.CantidadVentasAcreditadas),
            FacturacionGeneral = ranking.Sum(m => m.TotalFacturado),
            RankingModelos = ranking
        };
    }

    // Intenta registrar el evento como procesado. Devuelve false si ya estaba (evento duplicado,
    // por ejemplo si RabbitMQ lo reentregó), en cuyo caso no hay que aplicar su efecto de nuevo.
    private static async Task<bool> EsEventoNuevoAsync(
        MySqlConnection conexion, MySqlTransaction transaccion, Guid eventoId, string tipoEvento)
    {
        await using MySqlCommand comando = conexion.CreateCommand();
        comando.Transaction = transaccion;
        comando.CommandText =
            "INSERT IGNORE INTO eventos_procesados (evento_id, tipo_evento, fecha_procesado) " +
            "VALUES (@eventoId, @tipoEvento, UTC_TIMESTAMP())";
        comando.Parameters.AddWithValue("@eventoId", eventoId.ToString());
        comando.Parameters.AddWithValue("@tipoEvento", tipoEvento);

        int filasAfectadas = await comando.ExecuteNonQueryAsync();
        return filasAfectadas > 0;
    }

    private static EstadisticaModelo LeerEstadisticaModelo(MySqlDataReader lector)
    {
        return new EstadisticaModelo
        {
            Modelo = lector.GetString("modelo"),
            CantidadReservasConfirmadas = lector.GetInt32("cantidad_reservas_confirmadas"),
            CantidadVentasAcreditadas = lector.GetInt32("cantidad_ventas_acreditadas"),
            TotalFacturado = lector.GetDecimal("total_facturado")
        };
    }
}
