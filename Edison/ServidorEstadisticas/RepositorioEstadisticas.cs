using Dominio.Database;
using MySqlConnector;

namespace ServidorEstadisticas;

public class RepositorioEstadisticas(FabricaDeConexiones fabrica)
{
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
}
