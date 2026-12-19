namespace ProyectoOdontologia.Tests.Persistencia;

using CapaDominio.Entidades;
using CapaInfraestructura.Persistencia;

public class OdontologoRepositorySqliteTests
{
    private static Odontologo CrearOdontologo(int id, string nombre, string matricula, int usuarioId)
    {
        return new Odontologo(
            id,
            nombre,
            matricula,
            "Odontología general",
            "12345678",
            usuarioId);
    }

    private static async Task<Usuario> CrearUsuarioAsync(
        UsuarioRepositorySqlite repositorio,
        string nombreUsuario,
        string email)
    {
        Usuario usuario = new Usuario(0, nombreUsuario, email, "hash", RolUsuario.Odontologo);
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
        OdontologoRepositorySqlite repositorio = new OdontologoRepositorySqlite(unitOfWork);
        UsuarioRepositorySqlite usuarios = new UsuarioRepositorySqlite(unitOfWork);
        Usuario usuario = await CrearUsuarioAsync(usuarios, "carlos", "carlos@example.com");
        Odontologo odontologo = CrearOdontologo(0, "Carlos", "MAT-001", usuario.Id);

        // Act
        await repositorio.AgregarOdontologo(odontologo);
        Odontologo? recuperado = await repositorio.ObtenerOdontologoPorId(odontologo.Id);

        // Assert
        Assert.NotNull(recuperado);
        Assert.True(odontologo.Id > 0);
        Assert.Equal(odontologo.Id, recuperado!.Id);
        Assert.Equal(usuario.Id, recuperado.UsuarioId);
        Assert.Equal("Carlos", recuperado.Nombre);
        Assert.Equal("MAT-001", recuperado.Matricula);
        Assert.Equal("Odontología general", recuperado.Especialidad);
        Assert.Equal("12345678", recuperado.Telefono);
    }

    [Fact]
    public async Task BuscarOdontologos_CriterioParcial_RetornaCoincidencias()
    {
        // Arrange
        await using SqliteTestDatabase baseDeDatos = new SqliteTestDatabase();
        await baseDeDatos.InicializarAsync();
        await using UnitOfWorkSqlite unitOfWork = baseDeDatos.CrearUnitOfWork();
        OdontologoRepositorySqlite repositorio = new OdontologoRepositorySqlite(unitOfWork);
        UsuarioRepositorySqlite usuarios = new UsuarioRepositorySqlite(unitOfWork);

        Usuario usuarioUno = await CrearUsuarioAsync(usuarios, "carlos", "carlos@example.com");
        Usuario usuarioDos = await CrearUsuarioAsync(usuarios, "laura", "laura@example.com");

        Odontologo primero = CrearOdontologo(0, "Carlos", "MAT-001", usuarioUno.Id);
        Odontologo segundo = CrearOdontologo(0, "Laura", "MAT-002", usuarioDos.Id);

        await repositorio.AgregarOdontologo(primero);
        await repositorio.AgregarOdontologo(segundo);

        // Act
        List<Odontologo> resultados = await repositorio.BuscarOdontologos("MAT-002");

        // Assert
        Odontologo unico = Assert.Single(resultados);
        Assert.Equal(segundo.Id, unico.Id);
    }

    [Fact]
    public async Task ActualizarYEliminar_ReflejaLosCambios()
    {
        // Arrange
        await using SqliteTestDatabase baseDeDatos = new SqliteTestDatabase();
        await baseDeDatos.InicializarAsync();
        await using UnitOfWorkSqlite unitOfWork = baseDeDatos.CrearUnitOfWork();
        OdontologoRepositorySqlite repositorio = new OdontologoRepositorySqlite(unitOfWork);
        UsuarioRepositorySqlite usuarios = new UsuarioRepositorySqlite(unitOfWork);
        Usuario usuario = await CrearUsuarioAsync(usuarios, "carlos", "carlos@example.com");
        Odontologo odontologo = CrearOdontologo(0, "Carlos", "MAT-001", usuario.Id);
        await repositorio.AgregarOdontologo(odontologo);

        Odontologo actualizado = new Odontologo(
            odontologo.Id,
            "Carlos",
            "MAT-001",
            "Ortodoncia",
            "87654321",
            usuario.Id);

        // Act
        await repositorio.ActualizarOdontologo(actualizado);
        Odontologo? recuperado = await repositorio.ObtenerOdontologoPorId(odontologo.Id);
        bool eliminado = await repositorio.EliminarOdontologo(odontologo.Id);
        Odontologo? despuesDeEliminar = await repositorio.ObtenerOdontologoPorId(odontologo.Id);

        // Assert
        Assert.NotNull(recuperado);
        Assert.Equal("Ortodoncia", recuperado!.Especialidad);
        Assert.Equal("87654321", recuperado.Telefono);
        Assert.True(eliminado);
        Assert.Null(despuesDeEliminar);
    }

    [Fact]
    public async Task BuscarOdontologos_CriterioParcial_InsensibleAMayusculas_RetornaCoincidencias()
    {
        // Arrange
        await using SqliteTestDatabase baseDeDatos = new SqliteTestDatabase();
        await baseDeDatos.InicializarAsync();
        await using UnitOfWorkSqlite unitOfWork = baseDeDatos.CrearUnitOfWork();
        OdontologoRepositorySqlite repositorio = new OdontologoRepositorySqlite(unitOfWork);
        UsuarioRepositorySqlite usuarios = new UsuarioRepositorySqlite(unitOfWork);

        Usuario usuario = await CrearUsuarioAsync(usuarios, "carlos", "carlos@example.com");
        Odontologo odontologo = new Odontologo(
            0,
            "Roberto",
            "MAT-500",
            "Ortodoncia",
            "12345678",
            usuario.Id);

        await repositorio.AgregarOdontologo(odontologo);

        // Act
        List<Odontologo> resultados = await repositorio.BuscarOdontologos("ortodon");

        // Assert
        Odontologo unico = Assert.Single(resultados);
        Assert.Equal(odontologo.Id, unico.Id);
    }

    [Fact]
    public async Task BuscarOdontologos_CriterioConPorcentaje_BuscaCaracterLiteralmente()
    {
        // Arrange
        await using SqliteTestDatabase baseDeDatos = new SqliteTestDatabase();
        await baseDeDatos.InicializarAsync();
        await using UnitOfWorkSqlite unitOfWork = baseDeDatos.CrearUnitOfWork();
        OdontologoRepositorySqlite repositorio = new OdontologoRepositorySqlite(unitOfWork);
        UsuarioRepositorySqlite usuarios = new UsuarioRepositorySqlite(unitOfWork);

        Usuario usuarioUno = await CrearUsuarioAsync(usuarios, "carlos", "carlos@example.com");

        Odontologo conPorcentaje = new Odontologo(
            0,
            "Roberto",
            "MAT-50%",
            "50 por ciento",
            "12345678",
            usuarioUno.Id);

        await repositorio.AgregarOdontologo(conPorcentaje);

        // Act
        List<Odontologo> resultados = await repositorio.BuscarOdontologos("50%");

        // Assert
        Odontologo unico = Assert.Single(resultados);
        Assert.Equal(conPorcentaje.Id, unico.Id);
    }
}
