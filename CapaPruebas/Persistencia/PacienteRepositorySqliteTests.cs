namespace ProyectoOdontologia.Tests.Persistencia;

using CapaDominio.Entidades;
using CapaInfraestructura.Persistencia;
using Microsoft.Data.Sqlite;

public class PacienteRepositorySqliteTests
{
    private static Paciente CrearPaciente(int id, string nombre, string apellido, string email, int? usuarioId = null)
    {
        return new Paciente(
            id,
            nombre,
            apellido,
            new DateTime(1990, 1, 1),
            "555-0100",
            email,
            usuarioId);
    }

    private static async Task<Usuario> CrearUsuarioAsync(
        UsuarioRepositorySqlite repositorio,
        string nombreUsuario,
        string email)
    {
        Usuario usuario = new Usuario(0, nombreUsuario, email, "hash", RolUsuario.Paciente);
        await repositorio.AgregarAsync(usuario);
        return usuario;
    }

    [Fact]
    public async Task AgregarYRecuperar_PreservaTodosLosDatos()
    {
        // Arrange
        await using SqliteTestDatabase baseDeDatos = new SqliteTestDatabase();
        await baseDeDatos.InicializarAsync();
        await using UnitOfWorkSqlite unitOfWork = baseDeDatos.CrearUnitOfWork();
        PacienteRepositorySqlite repositorio = new PacienteRepositorySqlite(unitOfWork);
        UsuarioRepositorySqlite usuarios = new UsuarioRepositorySqlite(unitOfWork);
        Usuario usuario = await CrearUsuarioAsync(usuarios, "ana", "ana@example.com");
        Paciente paciente = CrearPaciente(0, "Ana", "Gómez", "ana-paciente@example.com", usuario.Id);

        // Act
        await repositorio.AgregarPaciente(paciente);
        Paciente? recuperado = await repositorio.ObtenerPacientePorId(paciente.Id);

        // Assert
        Assert.NotNull(recuperado);
        Assert.True(paciente.Id > 0);
        Assert.Equal(paciente.Id, recuperado!.Id);
        Assert.Equal(usuario.Id, recuperado.UsuarioId);
        Assert.Equal("Ana", recuperado.Nombre);
        Assert.Equal("Gómez", recuperado.Apellido);
        Assert.Equal(new DateTime(1990, 1, 1), recuperado.FechaNacimiento);
        Assert.Equal("555-0100", recuperado.Telefono);
        Assert.Equal("ana-paciente@example.com", recuperado.Email);
    }

    [Fact]
    public async Task BuscarPacientes_CriterioParcial_RetornaCoincidencias()
    {
        // Arrange
        await using SqliteTestDatabase baseDeDatos = new SqliteTestDatabase();
        await baseDeDatos.InicializarAsync();
        await using UnitOfWorkSqlite unitOfWork = baseDeDatos.CrearUnitOfWork();
        PacienteRepositorySqlite repositorio = new PacienteRepositorySqlite(unitOfWork);
        UsuarioRepositorySqlite usuarios = new UsuarioRepositorySqlite(unitOfWork);

        Usuario usuarioUno = await CrearUsuarioAsync(usuarios, "ana", "ana@example.com");
        Usuario usuarioDos = await CrearUsuarioAsync(usuarios, "luis", "luis@example.com");

        Paciente primero = CrearPaciente(0, "Ana", "Gómez", "ana-paciente@example.com", usuarioUno.Id);

        Paciente segundo = new Paciente(
            0,
            "Luis",
            "Pérez",
            new DateTime(1991, 2, 2),
            "555-0200",
            "luis-paciente@example.com",
            usuarioDos.Id);

        await repositorio.AgregarPaciente(primero);
        await repositorio.AgregarPaciente(segundo);

        // Act
        List<Paciente> resultados = await repositorio.BuscarPacientes("Gómez");

        // Assert
        Paciente unico = Assert.Single(resultados);
        Assert.Equal(primero.Id, unico.Id);
    }

    [Fact]
    public async Task AgregarPaciente_AsignaIdAutogeneradoPorSqlite()
    {
        // Arrange
        await using SqliteTestDatabase baseDeDatos = new SqliteTestDatabase();
        await baseDeDatos.InicializarAsync();
        await using UnitOfWorkSqlite unitOfWork = baseDeDatos.CrearUnitOfWork();
        PacienteRepositorySqlite repositorio = new PacienteRepositorySqlite(unitOfWork);
        Paciente primero = CrearPaciente(0, "Ana", "Gómez", "ana@example.com");
        Paciente segundo = CrearPaciente(0, "Luis", "Pérez", "luis@example.com");

        // Act
        await repositorio.AgregarPaciente(primero);
        await repositorio.AgregarPaciente(segundo);

        // Assert
        Assert.Equal(1, primero.Id);
        Assert.Equal(2, segundo.Id);
    }

    [Fact]
    public async Task ActualizarYEliminar_ReflejaLosCambios()
    {
        // Arrange
        await using SqliteTestDatabase baseDeDatos = new SqliteTestDatabase();
        await baseDeDatos.InicializarAsync();
        await using UnitOfWorkSqlite unitOfWork = baseDeDatos.CrearUnitOfWork();
        PacienteRepositorySqlite repositorio = new PacienteRepositorySqlite(unitOfWork);
        UsuarioRepositorySqlite usuarios = new UsuarioRepositorySqlite(unitOfWork);
        Usuario usuario = await CrearUsuarioAsync(usuarios, "ana", "ana@example.com");
        Paciente paciente = CrearPaciente(0, "Ana", "Gómez", "ana@example.com", usuario.Id);
        await repositorio.AgregarPaciente(paciente);

        Paciente actualizado = CrearPaciente(paciente.Id, "Ana", "Gómez", "nueva@example.com", usuario.Id);

        // Act
        await repositorio.ActualizarPaciente(actualizado);
        Paciente? recuperado = await repositorio.ObtenerPacientePorId(paciente.Id);
        bool eliminado = await repositorio.EliminarPaciente(paciente.Id);
        Paciente? despuesDeEliminar = await repositorio.ObtenerPacientePorId(paciente.Id);

        // Assert
        Assert.NotNull(recuperado);
        Assert.Equal("nueva@example.com", recuperado!.Email);
        Assert.True(eliminado);
        Assert.Null(despuesDeEliminar);
    }

    [Fact]
    public async Task VincularUsuario_ActualizaSoloElUsuarioIdEnSqlite()
    {
        // Arrange
        await using SqliteTestDatabase baseDeDatos = new SqliteTestDatabase();
        await baseDeDatos.InicializarAsync();
        await using UnitOfWorkSqlite unitOfWork = baseDeDatos.CrearUnitOfWork();
        PacienteRepositorySqlite repositorio = new PacienteRepositorySqlite(unitOfWork);
        UsuarioRepositorySqlite usuarios = new UsuarioRepositorySqlite(unitOfWork);
        Usuario usuario = await CrearUsuarioAsync(usuarios, "ana", "ana@example.com");
        Paciente paciente = new Paciente(
            0,
            "Ana",
            "Gómez",
            new DateTime(1990, 1, 1),
            "555-0100",
            "ana-paciente@example.com");

        await repositorio.AgregarPaciente(paciente);

        // Act
        await repositorio.VincularUsuarioAsync(paciente.Id, usuario.Id);

        // Assert
        Paciente? recuperado = await repositorio.ObtenerPacientePorId(paciente.Id);
        Assert.NotNull(recuperado);
        Assert.Equal(usuario.Id, recuperado!.UsuarioId);
        Assert.Equal("ana-paciente@example.com", recuperado.Email);
    }

    [Fact]
    public async Task AgregarPaciente_ConTransaccionExterna_AsignaIdAntesDelCommit()
    {
        // Arrange
        await using SqliteTestDatabase baseDeDatos = new SqliteTestDatabase();
        await baseDeDatos.InicializarAsync();
        await using UnitOfWorkSqlite unitOfWork = baseDeDatos.CrearUnitOfWork();
        PacienteRepositorySqlite repositorio = new PacienteRepositorySqlite(unitOfWork);
        Paciente paciente = CrearPaciente(0, "Ana", "Gomez", "ana@example.com");

        // Act
        await unitOfWork.BeginTransactionAsync();
        await repositorio.AgregarPaciente(paciente);

        // Assert
        Assert.Equal(1, paciente.Id);

        await unitOfWork.CommitAsync();
        Paciente? recuperado = await repositorio.ObtenerPacientePorId(paciente.Id);
        Assert.NotNull(recuperado);
    }

    [Fact]
    public async Task VincularUsuarioAsync_MismoUsuarioIdEnDosPacientes_LanzaSqliteExceptionUnique()
    {
        // Arrange
        await using SqliteTestDatabase baseDeDatos = new SqliteTestDatabase();
        await baseDeDatos.InicializarAsync();
        await using UnitOfWorkSqlite unitOfWork = baseDeDatos.CrearUnitOfWork();
        PacienteRepositorySqlite repositorio = new PacienteRepositorySqlite(unitOfWork);
        UsuarioRepositorySqlite usuarios = new UsuarioRepositorySqlite(unitOfWork);
        Usuario usuario = await CrearUsuarioAsync(usuarios, "ana", "ana@example.com");
        Paciente primero = CrearPaciente(0, "Ana", "Gomez", "ana@example.com");
        Paciente segundo = CrearPaciente(0, "Luis", "Perez", "luis@example.com");
        await repositorio.AgregarPaciente(primero);
        await repositorio.AgregarPaciente(segundo);
        await repositorio.VincularUsuarioAsync(primero.Id, usuario.Id);

        // Act & Assert
        SqliteException excepcion = await Assert.ThrowsAsync<SqliteException>(
            () => repositorio.VincularUsuarioAsync(segundo.Id, usuario.Id));

        Assert.Equal(19, excepcion.SqliteErrorCode);
        Assert.Contains("UNIQUE", excepcion.Message);
    }

    [Fact]
    public async Task BuscarPacientes_CriterioParcial_InsensibleAMayusculas_RetornaCoincidencias()
    {
        // Arrange
        await using SqliteTestDatabase baseDeDatos = new SqliteTestDatabase();
        await baseDeDatos.InicializarAsync();
        await using UnitOfWorkSqlite unitOfWork = baseDeDatos.CrearUnitOfWork();
        PacienteRepositorySqlite repositorio = new PacienteRepositorySqlite(unitOfWork);
        UsuarioRepositorySqlite usuarios = new UsuarioRepositorySqlite(unitOfWork);

        Usuario usuario = await CrearUsuarioAsync(usuarios, "ana", "ana@example.com");
        Paciente paciente = CrearPaciente(0, "Ana", "Gómez", "ana-paciente@example.com", usuario.Id);
        await repositorio.AgregarPaciente(paciente);

        // Act
        List<Paciente> resultados = await repositorio.BuscarPacientes("ana");

        // Assert
        Paciente unico = Assert.Single(resultados);
        Assert.Equal(paciente.Id, unico.Id);
    }

    [Fact]
    public async Task BuscarPacientes_CriterioConPorcentaje_BuscaCaracterLiteralmente()
    {
        // Arrange
        await using SqliteTestDatabase baseDeDatos = new SqliteTestDatabase();
        await baseDeDatos.InicializarAsync();
        await using UnitOfWorkSqlite unitOfWork = baseDeDatos.CrearUnitOfWork();
        PacienteRepositorySqlite repositorio = new PacienteRepositorySqlite(unitOfWork);
        UsuarioRepositorySqlite usuarios = new UsuarioRepositorySqlite(unitOfWork);

        Usuario usuarioUno = await CrearUsuarioAsync(usuarios, "ana", "ana@example.com");
        Usuario usuarioDos = await CrearUsuarioAsync(usuarios, "luis", "luis@example.com");

        Paciente conPorcentaje = new Paciente(
            0,
            "Ana",
            "Gómez",
            new DateTime(1990, 1, 1),
            "555-01%",
            "ana-porcentaje@example.com",
            usuarioUno.Id);

        Paciente sinPorcentaje = new Paciente(
            0,
            "Luis",
            "Pérez",
            new DateTime(1991, 2, 2),
            "555-0100",
            "luis@example.com",
            usuarioDos.Id);

        await repositorio.AgregarPaciente(conPorcentaje);
        await repositorio.AgregarPaciente(sinPorcentaje);

        // Act
        List<Paciente> resultados = await repositorio.BuscarPacientes("555-01%");

        // Assert
        Paciente unico = Assert.Single(resultados);
        Assert.Equal(conPorcentaje.Id, unico.Id);
    }
}
