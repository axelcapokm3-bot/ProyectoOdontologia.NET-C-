namespace ProyectoOdontologia.Tests.Servicios;

using CapaDominio.Entidades;
using ProyectoOdontologia.CapaAplicacion.Excepciones;
using Moq;
using ProyectoOdontologia.CapaAplicacion.ServiciosAplicacion;
using global::CapaAplicacion.Interfaces;

public class PacienteServiceVinculacionTests
{
    private readonly Mock<IRepositorioPaciente> _mockPacientes;
    private readonly Mock<IRepositorioUsuario> _mockUsuarios;
    private readonly Mock<IUnitOfWork> _mockUnitOfWork;
    private readonly PacienteService _servicio;

    public PacienteServiceVinculacionTests()
    {
        _mockPacientes = new Mock<IRepositorioPaciente>();
        _mockUsuarios = new Mock<IRepositorioUsuario>();
        _mockUnitOfWork = new Mock<IUnitOfWork>();

        _servicio = new PacienteService(
            _mockPacientes.Object,
            _mockUsuarios.Object,
            _mockUnitOfWork.Object);
    }

    private static Paciente CrearPaciente(int id = 1, int? usuarioId = null)
    {
        return new Paciente(
            id,
            "Ana",
            "Gómez",
            new DateTime(1990, 1, 1),
            "555-0100",
            "ana@example.com",
            usuarioId);
    }

    private static Usuario CrearUsuario(int id = 7, RolUsuario rol = RolUsuario.Paciente)
    {
        return new Usuario(id, "ana", "ana@example.com", "hash", rol);
    }

    [Fact]
    public async Task VincularUsuarioAsync_DatosValidos_VinculaYPersisteEnLaTransaccion()
    {
        // Arrange
        Paciente paciente = CrearPaciente();
        _mockPacientes
            .Setup(r => r.ObtenerPacientePorId(1))
            .ReturnsAsync(paciente);
        _mockUsuarios
            .Setup(r => r.ObtenerPorIdAsync(7))
            .ReturnsAsync(CrearUsuario());
        _mockPacientes
            .Setup(r => r.ObtenerPacientePorUsuarioIdAsync(7))
            .ReturnsAsync((Paciente?)null);

        // Act
        await _servicio.VincularUsuarioAsync(1, 7);

        // Assert
        Assert.Equal(7, paciente.UsuarioId);
        _mockPacientes.Verify(
            r => r.VincularUsuarioAsync(1, 7),
            Times.Once);
        _mockUnitOfWork.Verify(u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task VincularUsuarioAsync_PacienteInexistente_LanzaPacienteNoEncontradoYRevierte()
    {
        // Arrange
        _mockPacientes
            .Setup(r => r.ObtenerPacientePorId(99))
            .ReturnsAsync((Paciente?)null);

        // Act & Assert
        await Assert.ThrowsAsync<RecursoNoEncontradoException>(
            () => _servicio.VincularUsuarioAsync(99, 7));

        _mockPacientes.Verify(r => r.VincularUsuarioAsync(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
        _mockUnitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task VincularUsuarioAsync_UsuarioInexistente_LanzaDomainExceptionYRevierte()
    {
        // Arrange
        _mockPacientes
            .Setup(r => r.ObtenerPacientePorId(1))
            .ReturnsAsync(CrearPaciente());
        _mockUsuarios
            .Setup(r => r.ObtenerPorIdAsync(7))
            .ReturnsAsync((Usuario?)null);

        // Act & Assert
        await Assert.ThrowsAsync<AplicacionException>(
            () => _servicio.VincularUsuarioAsync(1, 7));

        _mockPacientes.Verify(r => r.VincularUsuarioAsync(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
        _mockUnitOfWork.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task VincularUsuarioAsync_UsuarioConRolDistinto_LanzaDomainExceptionYNoActualiza()
    {
        // Arrange
        _mockPacientes
            .Setup(r => r.ObtenerPacientePorId(1))
            .ReturnsAsync(CrearPaciente());
        _mockUsuarios
            .Setup(r => r.ObtenerPorIdAsync(7))
            .ReturnsAsync(CrearUsuario(rol: RolUsuario.Odontologo));

        // Act & Assert
        await Assert.ThrowsAsync<AplicacionException>(
            () => _servicio.VincularUsuarioAsync(1, 7));

        _mockPacientes.Verify(r => r.VincularUsuarioAsync(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task VincularUsuarioAsync_UsuarioVinculadoAOtroPaciente_LanzaDomainExceptionYNoActualiza()
    {
        // Arrange
        _mockPacientes
            .Setup(r => r.ObtenerPacientePorId(1))
            .ReturnsAsync(CrearPaciente());
        _mockUsuarios
            .Setup(r => r.ObtenerPorIdAsync(7))
            .ReturnsAsync(CrearUsuario());
        _mockPacientes
            .Setup(r => r.ObtenerPacientePorUsuarioIdAsync(7))
            .ReturnsAsync(CrearPaciente(id: 2, usuarioId: 7));

        // Act & Assert
        await Assert.ThrowsAsync<AplicacionException>(
            () => _servicio.VincularUsuarioAsync(1, 7));

        _mockPacientes.Verify(r => r.VincularUsuarioAsync(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
        _mockUnitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task VincularUsuarioAsync_PacienteYaVinculado_LanzaDomainExceptionYConservaElVinculo()
    {
        // Arrange
        Paciente paciente = CrearPaciente(usuarioId: 5);
        _mockPacientes
            .Setup(r => r.ObtenerPacientePorId(1))
            .ReturnsAsync(paciente);
        _mockUsuarios
            .Setup(r => r.ObtenerPorIdAsync(7))
            .ReturnsAsync(CrearUsuario());
        _mockPacientes
            .Setup(r => r.ObtenerPacientePorUsuarioIdAsync(7))
            .ReturnsAsync((Paciente?)null);

        // Act & Assert
        await Assert.ThrowsAsync<AplicacionException>(
            () => _servicio.VincularUsuarioAsync(1, 7));

        Assert.Equal(5, paciente.UsuarioId);
        _mockPacientes.Verify(r => r.VincularUsuarioAsync(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
    }
}
