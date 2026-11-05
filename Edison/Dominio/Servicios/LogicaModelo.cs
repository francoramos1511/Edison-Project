using Dominio.Administradores;
using Dominio.Excepciones;
using Dominio.Modelos;

namespace Dominio.Servicios;

public class LogicaModelo(AdministradorDeModelos administradorDeModelos, AdministradorDeReservas administradorDeReservas, LogicaHistorial logicaHistorial, SemaphoreSlim lockModelosYReservas)
{
    public event Action<Modelo, bool>? ModeloCambiado;

    public async Task<Modelo> AgregarModelo(Usuario creador, Modelo modelo)
    {
        Modelo modeloCreado;
        await lockModelosYReservas.WaitAsync();
        try
        {
            if (await administradorDeModelos.ObtenerModelo(modelo.Nombre) != null)
                throw new ModeloExistenteException("Ya existe un modelo con ese nombre.");

            if (modelo.Precio < 0)
                throw new OperacionInvalidaException("El precio no puede ser negativo.");

            if (modelo.StockInicial <= 0)
                throw new OperacionInvalidaException("El stock inicial debe ser mayor a 0.");

            modelo.UsuarioQueLoCreo = creador;
            modelo.disponible = true;

            modeloCreado = await administradorDeModelos.AgregarModelo(modelo);
            await logicaHistorial.RegistrarAccion(creador, TipoDeAccion.ModeloCreado, modelo.Nombre);
        }
        finally { lockModelosYReservas.Release(); }

        ModeloCambiado?.Invoke(modeloCreado, false);
        return modeloCreado;
    }

    public async Task<Modelo> ModificarModelo(Usuario solicitante, Modelo modeloModificado)
    {
        Modelo modeloActualizado;
        await lockModelosYReservas.WaitAsync();
        try
        {
            var modeloActual = await administradorDeModelos.ObtenerModelo(modeloModificado.Nombre);
            if (modeloActual == null)
                throw new ModeloNoEncontradoException("Modelo no encontrado.");

            if (modeloActual.UsuarioQueLoCreo.Nombre != solicitante.Nombre)
                throw new NoAutorizadoException("Solo el usuario que creó el modelo puede modificarlo.");

            if (modeloModificado.Precio < 0)
                throw new OperacionInvalidaException("El precio no puede ser negativo.");

            var reservasActivas = await administradorDeReservas.ObtenerReservasActivasDeModelo(modeloActual.Nombre);
            if (modeloModificado.StockInicial < reservasActivas.Count)
                throw new OperacionInvalidaException("El stock no puede ser menor a la cantidad de reservas activas.");

            modeloModificado.UsuarioQueLoCreo = modeloActual.UsuarioQueLoCreo;
            modeloModificado.Imagen = modeloModificado.Imagen ?? modeloActual.Imagen;
            modeloModificado.disponible = modeloModificado.StockInicial > reservasActivas.Count;

            modeloActualizado = await administradorDeModelos.ModificarModelo(modeloModificado);
            await logicaHistorial.RegistrarAccion(solicitante, TipoDeAccion.ModeloModificado, modeloModificado.Nombre);
        }
        finally { lockModelosYReservas.Release(); }

        ModeloCambiado?.Invoke(modeloActualizado, false);
        return modeloActualizado;
    }

    public async Task<DetalleModelo> ConsultarModelo(string nombreModelo)
    {
        await lockModelosYReservas.WaitAsync();
        try
        {
            var modelo = await administradorDeModelos.ObtenerModelo(nombreModelo);
            if (modelo == null)
                throw new Exception("Modelo no encontrado.");

            var reservasActivas = await administradorDeReservas.ObtenerReservasActivasDeModelo(nombreModelo);
            var unidadesReservadas = reservasActivas.Count;

            return new DetalleModelo
            {
                Modelo = modelo,
                UnidadesReservadas = unidadesReservadas,
                UnidadesDisponibles = Math.Max(0, modelo.StockInicial - unidadesReservadas)
            };
        }
        finally { lockModelosYReservas.Release(); }
    }

    public async Task<Modelo> EliminarModelo(Usuario solicitante, string nombreModelo)
    {
        Modelo modeloEliminado;
        await lockModelosYReservas.WaitAsync();
        try
        {
            var modelo = await administradorDeModelos.ObtenerModelo(nombreModelo);
            if (modelo == null)
                throw new ModeloNoEncontradoException("Modelo no encontrado.");

            if (modelo.UsuarioQueLoCreo.Nombre != solicitante.Nombre)
                throw new NoAutorizadoException("Solo el usuario que creó el modelo puede eliminarlo.");

            var reservasActivas = await administradorDeReservas.ObtenerReservasActivasDeModelo(nombreModelo);
            if (reservasActivas.Count > 0)
                throw new OperacionInvalidaException("No se puede eliminar un modelo con reservas activas.");

            modeloEliminado = (await administradorDeModelos.BorrarModelo(nombreModelo))!;
            await logicaHistorial.RegistrarAccion(solicitante, TipoDeAccion.ModeloEliminado, nombreModelo);
        }
        finally { lockModelosYReservas.Release(); }

        ModeloCambiado?.Invoke(modeloEliminado, true);
        return modeloEliminado;
    }

    public async Task<List<Modelo>> BuscarModelos(string? texto, decimal? precioMinimo, decimal? precioMaximo,
        DateTime? fechaDeEntregaLimite)
    {
        await lockModelosYReservas.WaitAsync();
        try
        {
            List<Modelo> modelos = await administradorDeModelos.ObtenerTodosLosModelosDisponibles();

            if (!string.IsNullOrWhiteSpace(texto))
                modelos = administradorDeModelos.ObtenerTodosLosModelosConTexto(texto, modelos);

            if (precioMinimo.HasValue || precioMaximo.HasValue)
                modelos = administradorDeModelos.ObtenerTodosLosModelosRangoPrecio(precioMinimo, precioMaximo, modelos);

            if (fechaDeEntregaLimite.HasValue)
                modelos = administradorDeModelos.ObtenerTodosLosModelosConFechaDeEntregaAntesDe(
                    fechaDeEntregaLimite.Value, modelos);

            return modelos;
        }
        finally { lockModelosYReservas.Release(); }
    }
}
