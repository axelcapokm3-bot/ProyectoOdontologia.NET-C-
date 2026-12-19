namespace ProyectoOdontologia.Tests.Concurrencia;

using CapaDominio.Entidades;
using CapaInfraestructura.Persistencia;
using Dapper;
using ProyectoOdontologia.Tests.Persistencia;

/// <summary>
/// Pruebas de generacion de IDs por SQLite (last_insert_rowid) en los
/// repositorios persistentes, reemplazando los antiguos contadores en memoria.
/// </summary>
public class IdAutoIncrementoConcurrenciaTests
{
    [Fact]
    public async Task AgregarEntidades_AsignaIdsAutogeneradosPorSqlite()
    {
        // Arrange
        await using SqliteTestDatabase baseDeDatos = new();
        await baseDeDatos.InicializarAsync();
        await using UnitOfWorkSqlite unitOfWork = baseDeDatos.CrearUnitOfWork();

        UsuarioRepositorySqlite usuarios = new(unitOfWork);
        PacienteRepositorySqlite pacientes = new(unitOfWork);
        OdontologoRepositorySqlite odontologos = new(unitOfWork);
        InsumoRepositorySqlite insumos = new(unitOfWork);
        TratamientoRepositorySqlite tratamientos = new(unitOfWork);
        TurnoRepositorySqlite turnos = new(unitOfWork);

        Usuario usuarioPaciente = new(0, "pac1", "pac1@example.com", "hash", RolUsuario.Paciente);
        Usuario usuarioOdontologo = new(0, "odo1", "odo1@example.com", "hash", RolUsuario.Odontologo);

        await usuarios.AgregarAsync(usuarioPaciente);
        await usuarios.AgregarAsync(usuarioOdontologo);

        Paciente paciente = new(
            0,
            "Ana",
            "Gomez",
            new DateTime(1990, 1, 1),
            "555-0001",
            "ana@example.com",
            usuarioPaciente.Id);

        await pacientes.AgregarPaciente(paciente);

        Odontologo odontologo = new(
            0,
            "Carlos",
            "MAT-001",
            "Odontologia General",
            "55500011",
            usuarioOdontologo.Id);

        await odontologos.AgregarOdontologo(odontologo);

        int maxInsumo = await unitOfWork.Connection.ExecuteScalarAsync<int>(
            "SELECT COALESCE(MAX(Id), 0) FROM Insumos;");
        int maxTratamiento = await unitOfWork.Connection.ExecuteScalarAsync<int>(
            "SELECT COALESCE(MAX(Id), 0) FROM Tratamientos;");

        Insumo insumo = new(0, "Anestesia", CategoriaInsumo.Anestesia, 100);
        await insumos.AgregarInsumo(insumo);

        Tratamiento tratamiento = new(
            0,
            "Limpieza",
            5000m,
            new List<TratamientoInsumo> { new TratamientoInsumo(0, insumo.Id, 1) });

        await tratamientos.AgregarTratamiento(tratamiento);

        foreach (TratamientoInsumo detalle in tratamiento.InsumosRequeridos)
        {
            Assert.Equal(tratamiento.Id, detalle.TratamientoId);
        }

        Turno turno = new(
            0,
            new DateTime(2026, 6, 1, 9, 0, 0),
            new DateTime(2026, 6, 1, 10, 0, 0),
            paciente.Id,
            odontologo.Id,
            tratamiento.Id);

        // Act
        int idTurno = await turnos.AgregarTurnoAsync(turno);

        // Assert
        Assert.Equal(1, usuarioPaciente.Id);
        Assert.Equal(2, usuarioOdontologo.Id);
        Assert.Equal(1, paciente.Id);
        Assert.Equal(1, odontologo.Id);
        Assert.Equal(maxInsumo + 1, insumo.Id);
        Assert.Equal(maxTratamiento + 1, tratamiento.Id);
        Assert.Equal(1, turno.Id);
        Assert.Equal(turno.Id, idTurno);

        int relaciones = await unitOfWork.Connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM TratamientoInsumos WHERE TratamientoId = @Id;",
            new { Id = tratamiento.Id });

        Assert.Equal(1, relaciones);
    }

    [Fact]
    public async Task AgregarInsumos_GeneraIdsConsecutivos()
    {
        // Arrange
        await using SqliteTestDatabase baseDeDatos = new();
        await baseDeDatos.InicializarAsync();
        await using UnitOfWorkSqlite unitOfWork = baseDeDatos.CrearUnitOfWork();
        InsumoRepositorySqlite repositorio = new(unitOfWork);

        int maxInsumo = await unitOfWork.Connection.ExecuteScalarAsync<int>(
            "SELECT COALESCE(MAX(Id), 0) FROM Insumos;");

        Insumo primero = new(0, "Insumo Uno", CategoriaInsumo.Anestesia, 100);
        Insumo segundo = new(0, "Insumo Dos", CategoriaInsumo.Descartable, 200);
        Insumo tercero = new(0, "Insumo Tres", CategoriaInsumo.Instrumental, 300);

        // Act
        await repositorio.AgregarInsumo(primero);
        await repositorio.AgregarInsumo(segundo);
        await repositorio.AgregarInsumo(tercero);

        // Assert
        Assert.Equal(maxInsumo + 1, primero.Id);
        Assert.Equal(maxInsumo + 2, segundo.Id);
        Assert.Equal(maxInsumo + 3, tercero.Id);
    }

    [Fact]
    public async Task AgregarInsumo_ConTransaccionExterna_AsignaIdAntesDelCommit()
    {
        // Arrange
        await using SqliteTestDatabase baseDeDatos = new();
        await baseDeDatos.InicializarAsync();
        await using UnitOfWorkSqlite unitOfWork = baseDeDatos.CrearUnitOfWork();
        InsumoRepositorySqlite repositorio = new(unitOfWork);
        Insumo insumo = new(0, "Insumo Uno", CategoriaInsumo.Anestesia, 100);
        int maxInsumo = await unitOfWork.Connection.ExecuteScalarAsync<int>(
            "SELECT COALESCE(MAX(Id), 0) FROM Insumos;");

        // Act
        await unitOfWork.IniciarTransaccionAsync();
        await repositorio.AgregarInsumo(insumo);

        // Assert
        Assert.Equal(maxInsumo + 1, insumo.Id);

        await unitOfWork.RollbackAsync();
        Assert.Null(await repositorio.ObtenerInsumoPorId(insumo.Id));
    }
}
