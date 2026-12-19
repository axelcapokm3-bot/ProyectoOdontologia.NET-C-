namespace ProyectoOdontologia.CapaAplicacion.Excepciones;

using System;

public class AplicacionException : Exception
{
    public AplicacionException(string message)
        : base(message)
    {
    }

    public AplicacionException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public AplicacionException(object identifier)
        : base(identifier.ToString() ?? string.Empty)
    {
    }

    public AplicacionException(object identifier, Exception innerException)
        : base(identifier.ToString() ?? string.Empty, innerException)
    {
    }
}
