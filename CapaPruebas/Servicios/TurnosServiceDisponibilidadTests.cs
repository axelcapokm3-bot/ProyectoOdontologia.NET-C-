namespace ProyectoOdontologia.Tests.Servicios;

using System.Globalization;
using CapaDominio.Entidades;
using Moq;
using ProyectoOdontologia.CapaAplicacion.DtosOutput;
using ProyectoOdontologia.CapaAplicacion.ServiciosAplicacion;
using ProyectoOdontologia.Tests.Helpers;
using global::CapaAplicacion.Interfaces;

public class TurnosServiceDisponibilidadTests
{
    private readonly Mock<IRepositorioTurnos> _mockRepositorio;
    private readonly Mock<IRepositorioTratamiento> _mockTratamientos;
    private readonly Mock<IRepositorioPaciente> _mockPacientes;
    private readonly TurnosService _servicio;

    public TurnosServiceDisponibilidadTests()
    {
        _mockRepositorio = new Mock<IRepositorioTurnos>();
        _mockTratamientos = new Mock<IRepositorioTratamiento>();
        _mockPacientes = new Mock<IRepositorioPaciente>();
        _servicio = new TurnosService(
            _mockRepositorio.Object,
            _mockTratamientos.Object,
            _mockPacientes.Object,
            new UnitOfWorkNulo());
    }

    private void ConfigurarTurnos(DateTime fecha, List<Turno> turnos)
    {
        _mockRepositorio
            .Setup(r => r.ObtenerTurnosActivosDelDiaAsync(1, fecha, It.IsAny<CancellationToken>()))
            .ReturnsAsync(turnos);
    }

    [Fact]
    public async Task ObtenerHorariosDisponiblesAsync_DiaSinTurnos_RetornaTodosLosBloques()
    {
        DateTime fecha = DateTime.Today.AddDays(1);
        DateOnly fechaConsultada = DateOnly.FromDateTime(fecha);
        ConfigurarTurnos(fecha, new List<Turno>());

        List<HorarioDisponibleDto> horarios = await _servicio.ObtenerHorariosDisponiblesAsync(1, fechaConsultada);

        Assert.Equal(16, horarios.Count);
        Assert.Equal("08:00", horarios[0].HoraInicio);
        Assert.Equal("08:30", horarios[0].HoraFin);
        Assert.Equal(
            fecha.AddHours(8).ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture),
            horarios[0].FechaHoraInicio);
        Assert.Equal(
            fecha.AddHours(8).AddMinutes(30).ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture),
            horarios[0].FechaHoraFin);
        Assert.Equal("11:30", horarios[7].HoraInicio);
        Assert.Equal("12:00", horarios[7].HoraFin);
        Assert.Equal("16:00", horarios[8].HoraInicio);
        Assert.Equal("16:30", horarios[8].HoraFin);
        Assert.Equal("19:30", horarios[15].HoraInicio);
        Assert.Equal("20:00", horarios[15].HoraFin);
    }

    [Fact]
    public async Task ObtenerHorariosDisponiblesAsync_TurnoActivo_OmiteSoloSuBloque()
    {
        DateTime fecha = DateTime.Today.AddDays(1);
        Turno turno = new Turno(1, fecha.AddHours(9), fecha.AddHours(9).AddMinutes(30), 1, 1, 1);
        ConfigurarTurnos(fecha, new List<Turno> { turno });

        List<HorarioDisponibleDto> horarios = await _servicio.ObtenerHorariosDisponiblesAsync(
            1,
            DateOnly.FromDateTime(fecha));

        Assert.Equal(15, horarios.Count);
        Assert.DoesNotContain(horarios, h => h.HoraInicio == "09:00");
        Assert.Contains(horarios, h => h.HoraInicio == "08:30" && h.HoraFin == "09:00");
        Assert.Contains(horarios, h => h.HoraInicio == "09:30" && h.HoraFin == "10:00");
    }

    [Fact]
    public async Task ObtenerHorariosDisponiblesAsync_TurnoSolapadoParcial_OmiteBloquesAfectados()
    {
        DateTime fecha = DateTime.Today.AddDays(1);
        Turno turno = new Turno(1, fecha.AddHours(9).AddMinutes(15), fecha.AddHours(9).AddMinutes(45), 1, 1, 1);
        ConfigurarTurnos(fecha, new List<Turno> { turno });

        List<HorarioDisponibleDto> horarios = await _servicio.ObtenerHorariosDisponiblesAsync(
            1,
            DateOnly.FromDateTime(fecha));

        Assert.Equal(14, horarios.Count);
        Assert.DoesNotContain(horarios, h => h.HoraInicio == "09:00");
        Assert.DoesNotContain(horarios, h => h.HoraInicio == "09:30");
        Assert.Contains(horarios, h => h.HoraInicio == "08:30" && h.HoraFin == "09:00");
        Assert.Contains(horarios, h => h.HoraInicio == "10:00" && h.HoraFin == "10:30");
    }

    [Fact]
    public async Task ObtenerHorariosDisponiblesAsync_TurnoCancelado_NoBloqueaElHorario()
    {
        DateTime fecha = DateTime.Today.AddDays(1);
        Turno turno = new Turno(1, fecha.AddHours(9), fecha.AddHours(9).AddMinutes(30), 1, 1, 1);
        turno.Cancelar();
        ConfigurarTurnos(fecha, new List<Turno> { turno });

        List<HorarioDisponibleDto> horarios = await _servicio.ObtenerHorariosDisponiblesAsync(
            1,
            DateOnly.FromDateTime(fecha));

        Assert.Equal(16, horarios.Count);
        Assert.Contains(horarios, h => h.HoraInicio == "09:00" && h.HoraFin == "09:30");
    }

    [Fact]
    public async Task ObtenerHorariosDisponiblesAsync_FechaPasada_LanzaArgumentOutOfRangeException()
    {
        DateOnly ayer = DateOnly.FromDateTime(DateTime.Now).AddDays(-1);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => _servicio.ObtenerHorariosDisponiblesAsync(1, ayer));
    }

    [Fact]
    public async Task ObtenerHorariosDisponiblesAsync_FechaHoy_NoDevuelveBloquesConInicioPasado()
    {
        DateOnly hoy = DateOnly.FromDateTime(DateTime.Now);
        DateTime fecha = new DateTime(hoy.Year, hoy.Month, hoy.Day);
        ConfigurarTurnos(fecha, new List<Turno>());
        DateTime antesDeLaConsulta = DateTime.Now;

        List<HorarioDisponibleDto> horarios = await _servicio.ObtenerHorariosDisponiblesAsync(1, hoy);

        foreach (HorarioDisponibleDto horario in horarios)
        {
            DateTime inicio = DateTime.ParseExact(
                horario.FechaHoraInicio,
                "yyyy-MM-ddTHH:mm:ss",
                CultureInfo.InvariantCulture);

            Assert.True(inicio > antesDeLaConsulta);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task ObtenerHorariosDisponiblesAsync_OdontologoInvalido_LanzaArgumentOutOfRangeException(int odontologoId)
    {
        DateOnly fecha = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => _servicio.ObtenerHorariosDisponiblesAsync(odontologoId, fecha));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-30)]
    public async Task ObtenerHorariosDisponiblesAsync_DuracionInvalida_LanzaArgumentOutOfRangeException(int duracionMinutos)
    {
        DateOnly fecha = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => _servicio.ObtenerHorariosDisponiblesAsync(1, fecha, duracionMinutos));
    }

    [Fact]
    public async Task ObtenerHorariosDisponiblesAsync_DuracionSesentaMinutos_GeneraBloquesDeUnaHora()
    {
        DateTime fecha = DateTime.Today.AddDays(1);
        ConfigurarTurnos(fecha, new List<Turno>());

        List<HorarioDisponibleDto> horarios = await _servicio.ObtenerHorariosDisponiblesAsync(
            1,
            DateOnly.FromDateTime(fecha),
            60);

        Assert.Equal(8, horarios.Count);
        Assert.Equal("08:00", horarios[0].HoraInicio);
        Assert.Equal("09:00", horarios[0].HoraFin);
        Assert.Equal("16:00", horarios[4].HoraInicio);
        Assert.Equal("17:00", horarios[4].HoraFin);
    }

    [Fact]
    public async Task ObtenerHorariosDisponiblesAsync_JornadaCompletaOcupada_RetornaListaVacia()
    {
        DateTime fecha = DateTime.Today.AddDays(1);
        List<Turno> turnos = new List<Turno>
        {
            new Turno(1, fecha.AddHours(8), fecha.AddHours(12), 1, 1, 1),
            new Turno(2, fecha.AddHours(16), fecha.AddHours(20), 1, 1, 1)
        };
        ConfigurarTurnos(fecha, turnos);

        List<HorarioDisponibleDto> horarios = await _servicio.ObtenerHorariosDisponiblesAsync(
            1,
            DateOnly.FromDateTime(fecha));

        Assert.Empty(horarios);
    }

    [Fact]
    public async Task ObtenerHorariosDisponiblesAsync_ConsultaElRepositorioConOdontologoYFecha()
    {
        DateTime fecha = DateTime.Today.AddDays(1);
        ConfigurarTurnos(fecha, new List<Turno>());

        await _servicio.ObtenerHorariosDisponiblesAsync(1, DateOnly.FromDateTime(fecha));

        _mockRepositorio.Verify(
            r => r.ObtenerTurnosActivosDelDiaAsync(1, fecha, It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
