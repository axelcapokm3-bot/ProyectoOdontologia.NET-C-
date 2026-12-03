namespace ProyectoOdontologia.CapaAplicacion.DtosInput;

using System.ComponentModel.DataAnnotations;

public record VincularUsuarioRequestDto
{
    [Range(1, int.MaxValue, ErrorMessage = "El ID de usuario debe ser positivo.")]
    public int UsuarioId { get; init; }
}
