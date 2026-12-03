namespace ProyectoOdontologia.Tests.Dominio;

using CapaDominio.Entidades;
using CapaDominio.Excepciones;

public class PacienteVinculacionTests
{
    private static Paciente CrearPaciente(int? usuarioId = null)
    {
        return new Paciente(
            1,
            "Ana",
            "Gómez",
            new DateTime(1990, 1, 1),
            "555-0100",
            "ana@example.com",
            usuarioId);
    }

    [Fact]
    public void VincularUsuario_PacienteSinUsuario_AsignaElUsuarioId()
    {
        // Arrange
        Paciente paciente = CrearPaciente();

        // Act
        paciente.VincularUsuario(7);

        // Assert
        Assert.Equal(7, paciente.UsuarioId);
    }

    [Fact]
    public void VincularUsuario_PacienteYaVinculado_LanzaDomainException()
    {
        // Arrange
        Paciente paciente = CrearPaciente(usuarioId: 7);

        // Act & Assert
        Assert.Throws<DomainException>(() => paciente.VincularUsuario(8));
        Assert.Equal(7, paciente.UsuarioId);
    }

    [Fact]
    public void VincularUsuario_UsuarioIdNoPositivo_LanzaArgumentException()
    {
        // Arrange
        Paciente paciente = CrearPaciente();

        // Act & Assert
        Assert.Throws<ArgumentException>(() => paciente.VincularUsuario(0));
        Assert.Null(paciente.UsuarioId);
    }
}
