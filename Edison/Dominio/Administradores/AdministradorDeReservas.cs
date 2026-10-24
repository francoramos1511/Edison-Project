using Dominio.Database;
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
            "INSERT INTO reservas (nombre_usuario, nombre_modelo, fecha_creacion, fecha_ultima_actualizacion, estado) " +
            $"VALUES ({reserva.UsuarioQueReservo.Nombre}, {reserva.ModeloReservado.Nombre}, {reserva.FechaCreacion}, " +
            $"{reserva.FechaUltimaActualizacion}, {reserva.Estado.ToString()})";
        await comando.ExecuteNonQueryAsync();

        reserva.Id = (int)comando.LastInsertedId;
        return reserva;
    }

    public async Task<bool> ModificarReserva(Reserva reserva, EstadoReserva estadoAnterior)
    {
        await using MySqlConnection conexion = await fabrica.AbrirConexionAsync();
        await using MySqlCommand comando = conexion.CreateCommand();
        comando.CommandText =
            $"UPDATE reservas SET estado = {reserva.Estado.ToString()}, fecha_ultima_actualizacion = {reserva.FechaUltimaActualizacion} " +
            "WHERE id = {reserva.Id} AND estado = {estadoAnterior.ToString()}";

        return await comando.ExecuteNonQueryAsync() == 1;
    }

    public async Task<List<Reserva>> ObtenerTodasLasReservas()
    {
        return await ConsultarReservas("");
    }

    public async Task<Reserva?> ObtenerReserva(int id)
    {
        return (await ConsultarReservas($"WHERE reservas.id = {id}")).FirstOrDefault();
    }

    public async Task<List<Reserva>> ObtenerReservasDeModelo(string nombreDeModelo)
    {
        return await ConsultarReservas($"WHERE reservas.nombre_modelo = {nombreDeModelo}");
    }

    public async Task<List<Reserva>> ObtenerReservasActivasDeModelo(string nombreDeModelo)
    {
        return await ConsultarReservas($"WHERE reservas.nombre_modelo = {nombreDeModelo} " +
                                       "AND reservas.estado IN ('Pendiente', 'Confirmada')");
    }

    public async Task<List<Reserva>> ObtenerReservasDeUsuario(string nombreDeUsuario)
    {
        return await ConsultarReservas($"WHERE reservas.nombre_usuario = {nombreDeUsuario}");
    }

    private async Task<List<Reserva>> ConsultarReservas(string condicion)
    {
        await using MySqlConnection conexion = await fabrica.AbrirConexionAsync();
        await using MySqlCommand comando = conexion.CreateCommand();
        comando.CommandText = "SELECT * FROM reservas JOIN modelos ON modelos.nombre = reservas.nombre_modelo " +
                              $"{condicion} ORDER BY reservas.id";

        await using MySqlDataReader lector = await comando.ExecuteReaderAsync();
        List<Reserva> reservas = new();
        while (await lector.ReadAsync())
            reservas.Add(new Reserva
            {
                Id = lector.GetInt32("id"),
                UsuarioQueReservo = new Usuario { Nombre = lector.GetString("nombre_usuario") },
                ModeloReservado = AdministradorDeModelos.LeerModelo(lector),
                FechaCreacion = lector.GetDateTime("fecha_creacion"),
                FechaUltimaActualizacion = lector.GetDateTime("fecha_ultima_actualizacion"),
                Estado = Enum.Parse<EstadoReserva>(lector.GetString("estado"))
            });
        return reservas;
    }
}