namespace ProyectoOdontologia.CapaAplicacion.Excepciones;

using System;

public class ConflictoNegocioException : AplicacionException
{
    public ConflictoNegocioException(string message)
        : base(message)
    {
    }

    public ConflictoNegocioException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public ConflictoNegocioException(object identifier)
        : base(identifier.ToString() ?? string.Empty)
    {
    }

    public ConflictoNegocioException(object identifier, Exception innerException)
        : base(identifier.ToString() ?? string.Empty, innerException)
    {
    }
}
