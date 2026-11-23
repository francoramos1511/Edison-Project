using Common.Eventos;
using Dominio.Database;
using MySqlConnector;
using ServidorPagos.Modelos;


namespace ServidorPagos;

public class RepositorioPagos(FabricaDeConexiones fabrica)
{
    public async Task GuardarReservaConfirmadaAsync(ReservaConfirmada reserva)
    {
        await using MySqlConnection conexion = await fabrica.AbrirConexionAsync();
        await using MySqlCommand comando = conexion.CreateCommand();
        comando.CommandText =
            "INSERT IGNORE INTO reservas (id_reserva, usuario, modelo, precio, estado) " +
            "VALUES (@id, @usuario, @modelo, @precio, 'Confirmada')";
        comando.Parameters.AddWithValue("@id", reserva.IdReserva);
        comando.Parameters.AddWithValue("@usuario", reserva.Usuario);
        comando.Parameters.AddWithValue("@modelo", reserva.Modelo);
        comando.Parameters.AddWithValue("@precio", reserva.Precio);
        await comando.ExecuteNonQueryAsync();
    }

    public async Task CancelarReservaAsync(int idReserva)
    {
        await EjecutarAsync("UPDATE reservas SET estado = 'Cancelada' WHERE id_reserva = @id", idReserva);
    }

    public async Task RechazarReservaAsync(int idReserva)
    {
        await EjecutarAsync("UPDATE reservas SET estado = 'Rechazada' WHERE id_reserva = @id", idReserva);
    }

    public async Task<Pago?> RegistrarPagoAsync(int idReserva)
    {
        await using MySqlConnection conexion = await fabrica.AbrirConexionAsync();
        await using MySqlTransaction transaccion = await conexion.BeginTransactionAsync();

        await using (MySqlCommand bloqueo = conexion.CreateCommand())
        {
            bloqueo.Transaction = transaccion;
            bloqueo.CommandText = "SELECT id_reserva FROM reservas WHERE id_reserva = @idReserva FOR UPDATE";
            bloqueo.Parameters.AddWithValue("@idReserva", idReserva);
            await bloqueo.ExecuteScalarAsync();
        }

        int idPago;
        await using (MySqlCommand comando = conexion.CreateCommand())
        {
            comando.Transaction = transaccion;
            comando.CommandText =
                "INSERT INTO pagos (id_reserva, monto, estado, fecha) " +
                "SELECT id_reserva, precio, 'Pendiente', UTC_TIMESTAMP() FROM reservas " +
                "WHERE id_reserva = @idReserva AND estado = 'Confirmada' AND id_pago_acreditado IS NULL " +
                "AND NOT EXISTS (SELECT 1 FROM pagos WHERE id_reserva = @idReserva AND estado = 'Pendiente')";
            comando.Parameters.AddWithValue("@idReserva", idReserva);

            if (await comando.ExecuteNonQueryAsync() == 0)
            {
                await transaccion.RollbackAsync();
                return null;
            }

            idPago = (int)comando.LastInsertedId;
        }

        await transaccion.CommitAsync();
        return await ObtenerPagoAsync(idPago);
    }

    public async Task<Pago> ProcesarPagoAsync(int id, bool acreditar)
    {
        if (!acreditar || await EjecutarAsync(
                "UPDATE pagos JOIN reservas ON reservas.id_reserva = pagos.id_reserva " +
                "SET pagos.estado = 'Acreditado', reservas.id_pago_acreditado = pagos.id " +
                "WHERE pagos.id = @id AND pagos.estado = 'Pendiente' " +
                "AND reservas.estado = 'Confirmada' AND reservas.id_pago_acreditado IS NULL", id) == 0)
            await EjecutarAsync("UPDATE pagos SET estado = 'Rechazado' WHERE id = @id AND estado = 'Pendiente'", id);

        return (await ObtenerPagoAsync(id))!;
    }

    public async Task<Pago?> ObtenerPagoAsync(int id)
    {
        return (await ObtenerPagosAsync(id, null, null)).FirstOrDefault();
    }

    public async Task<List<Pago>> ObtenerPagosAsync(int? id, int? idReserva, string? usuario)
    {
        await using MySqlConnection conexion = await fabrica.AbrirConexionAsync();
        await using MySqlCommand comando = conexion.CreateCommand();
        comando.CommandText =
            "SELECT pagos.* FROM pagos JOIN reservas ON reservas.id_reserva = pagos.id_reserva " +
            "WHERE (@id IS NULL OR pagos.id = @id) AND (@idReserva IS NULL OR pagos.id_reserva = @idReserva) " +
            "AND (@usuario IS NULL OR reservas.usuario = @usuario) ORDER BY pagos.id";
        comando.Parameters.AddWithValue("@id", id);
        comando.Parameters.AddWithValue("@idReserva", idReserva);
        comando.Parameters.AddWithValue("@usuario", usuario);

        await using MySqlDataReader lector = await comando.ExecuteReaderAsync();
        List<Pago> pagos = new();
        while (await lector.ReadAsync())
            pagos.Add(new Pago
            {
                Id = lector.GetInt32("id"),
                IdReserva = lector.GetInt32("id_reserva"),
                Monto = lector.GetDecimal("monto"),
                Estado = Enum.Parse<EstadoPago>(lector.GetString("estado")),
                Fecha = lector.GetDateTime("fecha")
            });
        return pagos;
    }

    private async Task<int> EjecutarAsync(string sql, int id)
    {
        await using MySqlConnection conexion = await fabrica.AbrirConexionAsync();
        await using MySqlCommand comando = conexion.CreateCommand();
        comando.CommandText = sql;
        comando.Parameters.AddWithValue("@id", id);
        return await comando.ExecuteNonQueryAsync();
    }
}