namespace ProyectoOdontologia.CapaAplicacion.Excepciones;

using System;

public class RecursoNoEncontradoException : AplicacionException
{
    public RecursoNoEncontradoException(string message)
        : base(message)
    {
    }

    public RecursoNoEncontradoException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public RecursoNoEncontradoException(object identifier)
        : base(identifier.ToString() ?? string.Empty)
    {
    }

    public RecursoNoEncontradoException(object identifier, Exception innerException)
        : base(identifier.ToString() ?? string.Empty, innerException)
    {
    }
}
