namespace Dominio.Excepciones;

public class UsuarioExistenteException : Exception
{
    public UsuarioExistenteException(string mensaje) : base(mensaje) { }
}

public class CredencialesInvalidasException : Exception
{
    public CredencialesInvalidasException(string mensaje) : base(mensaje) { }
}

public class SesionInvalidaException : Exception
{
    public SesionInvalidaException(string mensaje) : base(mensaje) { }
}

public class ModeloExistenteException : Exception
{
    public ModeloExistenteException(string mensaje) : base(mensaje) { }
}

public class ModeloNoEncontradoException : Exception
{
    public ModeloNoEncontradoException(string mensaje) : base(mensaje) { }
}

public class NoAutorizadoException : Exception
{
    public NoAutorizadoException(string mensaje) : base(mensaje) { }
}

public class OperacionInvalidaException : Exception
{
    public OperacionInvalidaException(string mensaje) : base(mensaje) { }
}

public class VentaYaRegistradaException : Exception
{
    public VentaYaRegistradaException(string mensaje) : base(mensaje) { }
}
