namespace ProyectoOdontologia.Tests.Persistencia;

using CapaDominio.Entidades;
using CapaInfraestructura.Persistencia;

public class TurnoRepositoryDisponibilidadSqliteTests
{
    private static async Task SembrarReferenciasAsync(UnitOfWorkSqlite unitOfWork)
    {
        TratamientoRepositorySqlite tratamientos = new TratamientoRepositorySqlite(unitOfWork);
        await tratamientos.AgregarTratamiento(
            new Tratamiento(
                0,
                "Consulta",
                1000m,
                new List<TratamientoInsumo>(),
                TimeSpan.FromMinutes(30)));

        PacienteRepositorySqlite pacientes = new PacienteRepositorySqlite(unitOfWork);
        await pacientes.AgregarPaciente(
            new Paciente(
                0,
                "Paciente",
                "Uno",
                new DateTime(1990, 1, 1),
                "555-0001",
                "paciente1@example.com"));

        OdontologoRepositorySqlite odontologos = new OdontologoRepositorySqlite(unitOfWork);
        await odontologos.AgregarOdontologo(
            new Odontologo(
                0,
                "Odontologo Uno",
                "MAT-1111",
                "Odontologia General",
                "55500011"));
    }

    [Fact]
    public async Task ObtenerTurnosActivosDelDiaAsync_ExcluyeCanceladosYOtrosDias()
    {
        await using SqliteTestDatabase baseDeDatos = new();
        await baseDeDatos.InicializarAsync();
        await using UnitOfWorkSqlite unitOfWork = baseDeDatos.CrearUnitOfWork();
        await SembrarReferenciasAsync(unitOfWork);

        TurnoRepositorySqlite repositorio = new TurnoRepositorySqlite(unitOfWork);
        DateTime fecha = new DateTime(2026, 6, 1);

        Turno activo = new Turno(0, fecha.AddHours(9), fecha.AddHours(9).AddMinutes(30), 1, 1, 1);
        await repositorio.AgregarTurnoAsync(activo);

        Turno cancelado = new Turno(0, fecha.AddHours(10), fecha.AddHours(10).AddMinutes(30), 1, 1, 1);
        cancelado.Cancelar();
        await repositorio.AgregarTurnoAsync(cancelado);

        Turno otroDia = new Turno(
            0,
            fecha.AddDays(1).AddHours(9),
            fecha.AddDays(1).AddHours(9).AddMinutes(30),
            1,
            1,
            1);
        await repositorio.AgregarTurnoAsync(otroDia);

        IReadOnlyList<Turno> resultado = await repositorio.ObtenerTurnosActivosDelDiaAsync(1, fecha);

        Turno unico = Assert.Single(resultado);
        Assert.Equal(activo.Id, unico.Id);
        Assert.Equal(EstadoTurno.Pendiente, unico.Estado);
    }
}
