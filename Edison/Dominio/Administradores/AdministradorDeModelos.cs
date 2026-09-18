using Dominio.Modelos;

namespace Dominio.Administradores;

public class AdministradorDeModelos
{
    private readonly List<Modelo> _modelos = new();
    private readonly object _lock = new();

    public Modelo AgregarModelo(Modelo modelo)
    {
        lock (_lock)
        {
            _modelos.Add(modelo);
        }

        return modelo;
    }

    public Modelo? BorrarModelo(string nombre)
    {
        lock (_lock)
        {
            var modelo = _modelos.FirstOrDefault(r => r.Nombre == nombre);
            if (modelo == null) return null;

            _modelos.Remove(modelo);
            return modelo;
        }
    }

    public Modelo ModificarModelo(Modelo modelo)
    {
        lock (_lock)
        {
            var index = _modelos.FindIndex(r => r.Nombre == modelo.Nombre);
            if (index == -1) throw new Exception("Modelo no encontrado.");

            _modelos[index] = modelo;
        }

        return modelo;
    }

    public List<Modelo> ObtenerTodosLosModelos()
    {
        lock (_lock)
        {
            return new List<Modelo>(_modelos);
        }
    }

    public Modelo? ObtenerModelo(string nombre)
    {
        lock (_lock)
        {
            return _modelos.FirstOrDefault(r => r.Nombre == nombre);
        }
    }

    public List<Modelo> ObtenerTodosLosModelosDisponibles()
    {
        lock (_lock)
        {
            return _modelos.FindAll(m => m.disponible);
        }
    }

    public List<Modelo> ObtenerTodosLosModelosConTexto(string busqueda, List<Modelo>? modelosYaFiltrados)
    {
        lock (_lock)
        {
            List<Modelo> aFiltrar = modelosYaFiltrados ?? _modelos;
            return aFiltrar.FindAll(m => m.Nombre.Contains(busqueda, StringComparison.OrdinalIgnoreCase)
                                         || m.Descripcion.Contains(busqueda, StringComparison.OrdinalIgnoreCase));
        }
    }

    public List<Modelo> ObtenerTodosLosModelosRangoPrecio(decimal? precioMin, decimal? precioMax, List<Modelo>? modelosYaFiltrados)
    {
        lock (_lock)
        {
            List<Modelo> aFiltrar = modelosYaFiltrados ?? _modelos;
            return aFiltrar.FindAll(m => m.Precio >= (precioMin ?? 0) && m.Precio <= (precioMax ?? decimal.MaxValue));
        }
    }

    public List<Modelo> ObtenerTodosLosModelosConFechaDeEntregaAntesDe(DateTime fechaLimite, List<Modelo>? modelosYaFiltrados)
    {
        lock (_lock)
        {
            List<Modelo> aFiltrar = modelosYaFiltrados ?? _modelos;
            return aFiltrar.FindAll(m => m.FechaDeEntregaPrometida <= fechaLimite);
        }
    }
}