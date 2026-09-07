using Dominio.Administradores;
using Dominio.Modelos;

namespace Dominio.Servicios;

public class LogicaModelo(AdministradorDeModelos administradorDeModelos, AdministradorDeReservas administradorDeReservas)
{
    public Modelo AgregarModelo(Usuario creador, Modelo modelo)
    {
        if (administradorDeModelos.ObtenerModelo(modelo.Nombre) != null)
            throw new Exception("Ya existe un modelo con ese nombre.");

        modelo.UsuarioQueLoCreo = creador;
        modelo.disponible = true;

        return administradorDeModelos.AgregarModelo(modelo);
    }

    public Modelo ModificarModelo(Usuario solicitante, Modelo modeloModificado)
    {
        var modeloActual = administradorDeModelos.ObtenerModelo(modeloModificado.Nombre);
        if (modeloActual == null)
            throw new Exception("Modelo no encontrado.");

        if (modeloActual.UsuarioQueLoCreo.Nombre != solicitante.Nombre)
            throw new Exception("Solo el usuario que creó el modelo puede modificarlo.");

        if (!modeloActual.disponible)
            throw new Exception("No se puede modificar un modelo sin unidades disponibles.");

        var reservasActivas = administradorDeReservas.ObtenerReservasActivasDeModelo(modeloActual.Nombre);
        if (modeloModificado.StockInicial != modeloActual.StockInicial && modeloModificado.StockInicial <= reservasActivas.Count)
            throw new Exception("El stock debe ser mayor a la cantidad de reservas existentes.");

        modeloModificado.UsuarioQueLoCreo = modeloActual.UsuarioQueLoCreo;
        modeloModificado.disponible = modeloModificado.StockInicial > reservasActivas.Count;

        return administradorDeModelos.ModificarModelo(modeloModificado);
    }
}
