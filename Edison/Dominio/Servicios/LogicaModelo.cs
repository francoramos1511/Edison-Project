using Dominio.Administradores;
using Dominio.Excepciones;
using Dominio.Modelos;

namespace Dominio.Servicios;

public class LogicaModelo(AdministradorDeModelos administradorDeModelos, AdministradorDeReservas administradorDeReservas, LogicaHistorial logicaHistorial, object lockModelosYReservas)
{
    private readonly object _lock = lockModelosYReservas;

    public Modelo AgregarModelo(Usuario creador, Modelo modelo)
    {
        lock (_lock)
        {
            if (administradorDeModelos.ObtenerModelo(modelo.Nombre) != null)
                throw new ModeloExistenteException("Ya existe un modelo con ese nombre.");

            if (modelo.Precio < 0)
                throw new OperacionInvalidaException("El precio no puede ser negativo.");

            if (modelo.StockInicial <= 0)
                throw new OperacionInvalidaException("El stock inicial debe ser mayor a 0.");

            modelo.UsuarioQueLoCreo = creador;
            modelo.disponible = true;

            var modeloCreado = administradorDeModelos.AgregarModelo(modelo);
            logicaHistorial.RegistrarAccion(creador, TipoDeAccion.ModeloCreado, modelo.Nombre);
            return modeloCreado;
        }
    }

    public Modelo ModificarModelo(Usuario solicitante, Modelo modeloModificado)
    {
        lock (_lock)
        {
            var modeloActual = administradorDeModelos.ObtenerModelo(modeloModificado.Nombre);
            if (modeloActual == null)
                throw new ModeloNoEncontradoException("Modelo no encontrado.");

            if (modeloActual.UsuarioQueLoCreo.Nombre != solicitante.Nombre)
                throw new NoAutorizadoException("Solo el usuario que creó el modelo puede modificarlo.");

            if (!modeloActual.disponible)
                throw new OperacionInvalidaException("No se puede modificar un modelo sin unidades disponibles.");

            if (modeloModificado.Precio < 0)
                throw new OperacionInvalidaException("El precio no puede ser negativo.");

            var reservasActivas = administradorDeReservas.ObtenerReservasActivasDeModelo(modeloActual.Nombre);
            if (modeloModificado.StockInicial != modeloActual.StockInicial && modeloModificado.StockInicial <= reservasActivas.Count)
                throw new OperacionInvalidaException("El stock debe ser mayor a la cantidad de reservas existentes.");

            modeloModificado.UsuarioQueLoCreo = modeloActual.UsuarioQueLoCreo;
            modeloModificado.Imagen = modeloModificado.Imagen ?? modeloActual.Imagen;
            modeloModificado.disponible = modeloModificado.StockInicial > reservasActivas.Count;

            var modeloActualizado = administradorDeModelos.ModificarModelo(modeloModificado);
            logicaHistorial.RegistrarAccion(solicitante, TipoDeAccion.ModeloModificado, modeloModificado.Nombre);
            return modeloActualizado;
        }
    }

    public DetalleModelo ConsultarModelo(string nombreModelo)
    {
        lock (_lock)
        {
            var modelo = administradorDeModelos.ObtenerModelo(nombreModelo);
            if (modelo == null)
                throw new Exception("Modelo no encontrado.");

            var reservasActivas = administradorDeReservas.ObtenerReservasActivasDeModelo(nombreModelo);
            var unidadesReservadas = reservasActivas.Count;

            return new DetalleModelo
            {
                Modelo = modelo,
                UnidadesReservadas = unidadesReservadas,
                UnidadesDisponibles = Math.Max(0, modelo.StockInicial - unidadesReservadas)
            };
        }
    }

    public Modelo EliminarModelo(Usuario solicitante, string nombreModelo)
    {
        lock (_lock)
        {
            var modelo = administradorDeModelos.ObtenerModelo(nombreModelo);
            if (modelo == null)
                throw new ModeloNoEncontradoException("Modelo no encontrado.");

            if (modelo.UsuarioQueLoCreo.Nombre != solicitante.Nombre)
                throw new NoAutorizadoException("Solo el usuario que creó el modelo puede eliminarlo.");

            var reservasActivas = administradorDeReservas.ObtenerReservasActivasDeModelo(nombreModelo);
            if (reservasActivas.Count > 0)
                throw new OperacionInvalidaException("No se puede eliminar un modelo con reservas activas.");

            var modeloEliminado = administradorDeModelos.BorrarModelo(nombreModelo)!;
            logicaHistorial.RegistrarAccion(solicitante, TipoDeAccion.ModeloEliminado, nombreModelo);
            return modeloEliminado;
        }
    }

    public List<Modelo> BuscarModelos(string? texto, decimal? precioMinimo, decimal? precioMaximo,
        DateTime? fechaDeEntregaLimite)
    {
        lock (_lock)
        {
            List<Modelo> modelos = administradorDeModelos.ObtenerTodosLosModelosDisponibles();

            if (!string.IsNullOrWhiteSpace(texto))
                modelos = administradorDeModelos.ObtenerTodosLosModelosConTexto(texto, modelos);

            if (precioMinimo.HasValue || precioMaximo.HasValue)
                modelos = administradorDeModelos.ObtenerTodosLosModelosRangoPrecio(precioMinimo, precioMaximo, modelos);

            if (fechaDeEntregaLimite.HasValue)
                modelos = administradorDeModelos.ObtenerTodosLosModelosConFechaDeEntregaAntesDe(
                    fechaDeEntregaLimite.Value, modelos);

            return modelos;
        }
    }
}
