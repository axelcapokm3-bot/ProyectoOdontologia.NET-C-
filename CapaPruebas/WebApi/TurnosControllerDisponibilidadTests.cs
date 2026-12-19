namespace ProyectoOdontologia.Tests.WebApi;

using System.Threading;
using System.Threading.Tasks;
using global::CapaAplicacion.Interfaces;
using CapaWebApi.Controllers;
using Microsoft.AspNetCore.Mvc;
using Moq;
using ProyectoOdontologia.CapaAplicacion.DtosOutput;

public class TurnosControllerDisponibilidadTests
{
    [Fact]
    public async Task ObtenerDisponibles_ParametrosValidos_RetornaOkConHorarios()
    {
        Mock<ITurnosService> servicio = new Mock<ITurnosService>();
        DateOnly fecha = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
        List<HorarioDisponibleDto> horarios = new List<HorarioDisponibleDto>
        {
            new HorarioDisponibleDto("08:00", "08:30", "2026-12-20T08:00:00", "2026-12-20T08:30:00")
        };
        servicio
            .Setup(s => s.ObtenerHorariosDisponiblesAsync(1, fecha, 30, It.IsAny<CancellationToken>()))
            .ReturnsAsync(horarios);

        TurnosController controller = new TurnosController(servicio.Object);

        ActionResult<List<HorarioDisponibleDto>> resultado = await controller.ObtenerDisponibles(
            1,
            fecha,
            30,
            CancellationToken.None);

        OkObjectResult ok = Assert.IsType<OkObjectResult>(resultado.Result);
        Assert.Same(horarios, ok.Value);
    }

    [Fact]
    public async Task ObtenerDisponibles_DuracionPorDefecto_InvocaServicioConTreintaMinutos()
    {
        Mock<ITurnosService> servicio = new Mock<ITurnosService>();
        DateOnly fecha = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
        servicio
            .Setup(s => s.ObtenerHorariosDisponiblesAsync(1, fecha, 30, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<HorarioDisponibleDto>());

        TurnosController controller = new TurnosController(servicio.Object);

        ActionResult<List<HorarioDisponibleDto>> resultado = await controller.ObtenerDisponibles(
            1,
            fecha,
            cancellationToken: CancellationToken.None);

        Assert.IsType<OkObjectResult>(resultado.Result);
        servicio.Verify(
            s => s.ObtenerHorariosDisponiblesAsync(1, fecha, 30, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerDisponibles_OdontologoInvalido_RetornaBadRequest()
    {
        Mock<ITurnosService> servicio = new Mock<ITurnosService>();
        DateOnly fecha = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
        TurnosController controller = new TurnosController(servicio.Object);

        ActionResult<List<HorarioDisponibleDto>> resultado = await controller.ObtenerDisponibles(
            0,
            fecha,
            30,
            CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado.Result);
        servicio.Verify(
            s => s.ObtenerHorariosDisponiblesAsync(
                It.IsAny<int>(),
                It.IsAny<DateOnly>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerDisponibles_DuracionInvalida_RetornaBadRequest()
    {
        Mock<ITurnosService> servicio = new Mock<ITurnosService>();
        DateOnly fecha = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
        TurnosController controller = new TurnosController(servicio.Object);

        ActionResult<List<HorarioDisponibleDto>> resultado = await controller.ObtenerDisponibles(
            1,
            fecha,
            0,
            CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado.Result);
        servicio.Verify(
            s => s.ObtenerHorariosDisponiblesAsync(
                It.IsAny<int>(),
                It.IsAny<DateOnly>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerDisponibles_FechaPasada_RetornaBadRequest()
    {
        Mock<ITurnosService> servicio = new Mock<ITurnosService>();
        DateOnly fecha = DateOnly.FromDateTime(DateTime.Today.AddDays(-1));
        TurnosController controller = new TurnosController(servicio.Object);

        ActionResult<List<HorarioDisponibleDto>> resultado = await controller.ObtenerDisponibles(
            1,
            fecha,
            30,
            CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado.Result);
        servicio.Verify(
            s => s.ObtenerHorariosDisponiblesAsync(
                It.IsAny<int>(),
                It.IsAny<DateOnly>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
