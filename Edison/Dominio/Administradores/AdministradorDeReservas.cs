using Dominio.Database;
using Dominio.Excepciones;
using Dominio.Modelos;
using MySqlConnector;

namespace Dominio.Administradores;

public class AdministradorDeReservas(FabricaDeConexiones fabrica)
{
    public async Task<Reserva> AgregarReserva(Reserva reserva)
    {
        await using MySqlConnection conexion = await fabrica.AbrirConexionAsync();
        await using MySqlCommand comando = conexion.CreateCommand();
        comando.CommandText =
            "INSERT INTO reservas (nombre_usuario, nombre_modelo, precio_reservado, fecha_creacion, fecha_ultima_actualizacion, estado) " +
            "VALUES (@usuario, @modelo, @precio, @creacion, @actualizacion, @estado)";
        comando.Parameters.AddWithValue("@usuario", reserva.UsuarioQueReservo.Nombre);
        comando.Parameters.AddWithValue("@modelo", reserva.ModeloReservado.Nombre);
        comando.Parameters.AddWithValue("@precio", reserva.PrecioReservado);
        comando.Parameters.AddWithValue("@creacion", reserva.FechaCreacion);
        comando.Parameters.AddWithValue("@actualizacion", reserva.FechaUltimaActualizacion);
        comando.Parameters.AddWithValue("@estado", reserva.Estado.ToString());
        await comando.ExecuteNonQueryAsync();

        reserva.Id = (int)comando.LastInsertedId;
        return reserva;
    }

    public async Task<bool> ModificarReserva(Reserva reserva, EstadoReserva estadoAnterior)
    {
        await using MySqlConnection conexion = await fabrica.AbrirConexionAsync();
        await using MySqlCommand comando = conexion.CreateCommand();
        comando.CommandText =
            "UPDATE reservas SET estado = @estado, fecha_ultima_actualizacion = @actualizacion " +
            "WHERE id = @id AND estado = @estadoAnterior";
        comando.Parameters.AddWithValue("@estado", reserva.Estado.ToString());
        comando.Parameters.AddWithValue("@actualizacion", reserva.FechaUltimaActualizacion);
        comando.Parameters.AddWithValue("@id", reserva.Id);
        comando.Parameters.AddWithValue("@estadoAnterior", estadoAnterior.ToString());

        return await comando.ExecuteNonQueryAsync() == 1;
    }

    public async Task<bool> RegistrarVenta(Reserva reserva)
    {
        await using MySqlConnection conexion = await fabrica.AbrirConexionAsync();
        await using MySqlCommand comando = conexion.CreateCommand();
        comando.CommandText =
            "UPDATE reservas SET estado = @estado, id_pago = @idPago, fecha_ultima_actualizacion = @actualizacion " +
            "WHERE id = @id AND estado = @estadoAnterior";
        comando.Parameters.AddWithValue("@estado", EstadoReserva.Vendida.ToString());
        comando.Parameters.AddWithValue("@idPago", reserva.IdPago);
        comando.Parameters.AddWithValue("@actualizacion", reserva.FechaUltimaActualizacion);
        comando.Parameters.AddWithValue("@id", reserva.Id);
        comando.Parameters.AddWithValue("@estadoAnterior", EstadoReserva.Confirmada.ToString());

        try
        {
            return await comando.ExecuteNonQueryAsync() == 1;
        }
        catch (MySqlException e) when (e.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            throw new VentaYaRegistradaException($"El pago #{reserva.IdPago} ya fue registrado como venta.");
        }
    }

    public async Task<List<Reserva>> ObtenerTodasLasReservas()
    {
        return await ConsultarReservas("");
    }

    public async Task<Reserva?> ObtenerReserva(int id)
    {
        return (await ConsultarReservas("WHERE reservas.id = @valor", id)).FirstOrDefault();
    }

    public async Task<List<Reserva>> ObtenerReservasDeModelo(string nombreDeModelo)
    {
        return await ConsultarReservas("WHERE reservas.nombre_modelo = @valor", nombreDeModelo);
    }

    public async Task<List<Reserva>> ObtenerReservasActivasDeModelo(string nombreDeModelo)
    {
        return await ConsultarReservas("WHERE reservas.nombre_modelo = @valor " +
                                       "AND reservas.estado IN ('Pendiente', 'Confirmada', 'Vendida')", nombreDeModelo);
    }

    public async Task<List<Reserva>> ObtenerReservasDeUsuario(string nombreDeUsuario)
    {
        return await ConsultarReservas("WHERE reservas.nombre_usuario = @valor", nombreDeUsuario);
    }

    private async Task<List<Reserva>> ConsultarReservas(string condicion, object? valor = null)
    {
        await using MySqlConnection conexion = await fabrica.AbrirConexionAsync();
        await using MySqlCommand comando = conexion.CreateCommand();
        comando.CommandText = "SELECT * FROM reservas JOIN modelos ON modelos.nombre = reservas.nombre_modelo " +
                              $"{condicion} ORDER BY reservas.id";
        comando.Parameters.AddWithValue("@valor", valor);

        await using MySqlDataReader lector = await comando.ExecuteReaderAsync();
        List<Reserva> reservas = new();
        while (await lector.ReadAsync())
            reservas.Add(new Reserva
            {
                Id = lector.GetInt32("id"),
                UsuarioQueReservo = new Usuario { Nombre = lector.GetString("nombre_usuario") },
                ModeloReservado = AdministradorDeModelos.LeerModelo(lector),
                PrecioReservado = lector.GetDecimal("precio_reservado"),
                FechaCreacion = lector.GetDateTime("fecha_creacion"),
                FechaUltimaActualizacion = lector.GetDateTime("fecha_ultima_actualizacion"),
                Estado = Enum.Parse<EstadoReserva>(lector.GetString("estado")),
                IdPago = lector.IsDBNull(lector.GetOrdinal("id_pago")) ? null : lector.GetInt32("id_pago")
            });
        return reservas;
    }
}