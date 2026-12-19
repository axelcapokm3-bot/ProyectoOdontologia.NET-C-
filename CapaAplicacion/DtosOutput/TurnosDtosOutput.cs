namespace ProyectoOdontologia.CapaAplicacion.DtosOutput;

public record TurnoDtoOutput(
    int Id,
    DateTime FechaHoraInicio,
    DateTime FechaHoraFin,
    int PacienteId,
    int OdontologoId,
    int TratamientoId,
    EstadoTurnoDto Estado
);
