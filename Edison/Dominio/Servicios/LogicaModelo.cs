using Dominio.Administradores;
using Dominio.Modelos;

namespace Dominio.Servicios;

public class LogicaModelo(AdministradorDeModelos administradorDeModelos)
{
    public Modelo AgregarModelo(Usuario creador, Modelo modelo)
    {
        if (administradorDeModelos.ObtenerModelo(modelo.Nombre) != null)
            throw new Exception("Ya existe un modelo con ese nombre.");

        modelo.UsuarioQueLoCreo = creador;
        modelo.disponible = true;

        return administradorDeModelos.AgregarModelo(modelo);
    }
}
