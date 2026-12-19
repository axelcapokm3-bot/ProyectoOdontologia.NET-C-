namespace ProyectoOdontologia.CapaAplicacion.Excepciones;

using CapaDominio.Excepciones;

public static class TraductorExcepcionesDominio
{
    public static AplicacionException Traducir(DomainException ex)
    {
        return ex switch
        {
            TurnoNoEncontradoException => new RecursoNoEncontradoException(ex.Message),
            PacienteNoEncontradoException => new RecursoNoEncontradoException(ex.Message),
            OdontologoNoEncontradoException => new RecursoNoEncontradoException(ex.Message),
            TratamientoNoEncontradoException => new RecursoNoEncontradoException(ex.Message),
            InsumoNoEncontradoException => new RecursoNoEncontradoException(ex.Message),

            TurnoSolapadoException => new ConflictoNegocioException(ex.Message),
            TurnoNoModificableException => new ConflictoNegocioException(ex.Message),
            StockInsuficienteException => new ConflictoNegocioException(ex.Message),

            _ => new AplicacionException(ex.Message)
        };
    }
}
