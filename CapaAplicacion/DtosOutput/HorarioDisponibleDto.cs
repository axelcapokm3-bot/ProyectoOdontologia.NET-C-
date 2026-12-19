namespace ProyectoOdontologia.CapaAplicacion.DtosOutput;

public record HorarioDisponibleDto(
    string HoraInicio,
    string HoraFin,
    string FechaHoraInicio,
    string FechaHoraFin)
{
    public string Inicio => FechaHoraInicio;

    public string Fin => FechaHoraFin;
}
