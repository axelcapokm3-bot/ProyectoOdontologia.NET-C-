namespace ProyectoOdontologia.Tests.WebApi;

using System.Text.Json;
using ProyectoOdontologia.CapaAplicacion.Excepciones;
using CapaWebApi.Middlewares;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

public class ExceptionHandlingMiddlewareTests
{
    private static async Task<ResultadoMiddleware> EjecutarAsync(Exception excepcion)
    {
        DefaultHttpContext contexto = new DefaultHttpContext();
        contexto.Request.Path = "/api/turnos";
        contexto.Response.Body = new MemoryStream();

        ExceptionHandlingMiddleware middleware = new ExceptionHandlingMiddleware(
            delegate { return Task.FromException(excepcion); },
            NullLogger<ExceptionHandlingMiddleware>.Instance);

        await middleware.InvokeAsync(contexto);

        contexto.Response.Body.Position = 0;
        ProblemDetails? problema = await JsonSerializer.DeserializeAsync<ProblemDetails>(
            contexto.Response.Body,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        return new ResultadoMiddleware(contexto, problema);
    }

    [Fact]
    public async Task InvokeAsync_RecursoNoEncontrado_Responde404()
    {
        // Act
        ResultadoMiddleware resultado = await EjecutarAsync(
            new RecursoNoEncontradoException("Turno con ID 77 no encontrado."));

        // Assert
        Assert.Equal(StatusCodes.Status404NotFound, resultado.Contexto.Response.StatusCode);
        Assert.Equal("application/problem+json", resultado.Contexto.Response.ContentType);
        Assert.NotNull(resultado.Problema);
        Assert.Equal(StatusCodes.Status404NotFound, resultado.Problema!.Status);
        Assert.Equal("Recurso no encontrado", resultado.Problema.Title);
        Assert.Contains("77", resultado.Problema.Detail);
    }

    [Fact]
    public async Task InvokeAsync_ConflictoNegocio_Responde409()
    {
        // Act
        ResultadoMiddleware resultado = await EjecutarAsync(
            new ConflictoNegocioException("El turno se solapa con otro turno existente."));

        // Assert
        Assert.Equal(StatusCodes.Status409Conflict, resultado.Contexto.Response.StatusCode);
        Assert.Equal("application/problem+json", resultado.Contexto.Response.ContentType);
        Assert.NotNull(resultado.Problema);
        Assert.Equal(StatusCodes.Status409Conflict, resultado.Problema!.Status);
        Assert.Equal("Conflicto de negocio", resultado.Problema.Title);
    }

    [Fact]
    public async Task InvokeAsync_AplicacionException_Responde400()
    {
        // Act
        ResultadoMiddleware resultado = await EjecutarAsync(
            new AplicacionException("Regla de negocio incumplida."));

        // Assert
        Assert.Equal(StatusCodes.Status400BadRequest, resultado.Contexto.Response.StatusCode);
        Assert.NotNull(resultado.Problema);
        Assert.Equal(StatusCodes.Status400BadRequest, resultado.Problema!.Status);
        Assert.Equal("Petición inválida", resultado.Problema.Title);
    }

    [Fact]
    public async Task InvokeAsync_UnauthorizedAccess_Responde401()
    {
        // Act
        ResultadoMiddleware resultado = await EjecutarAsync(
            new UnauthorizedAccessException("Credenciales inválidas."));

        // Assert
        Assert.Equal(StatusCodes.Status401Unauthorized, resultado.Contexto.Response.StatusCode);
        Assert.Equal("application/problem+json", resultado.Contexto.Response.ContentType);
        Assert.NotNull(resultado.Problema);
        Assert.Equal(StatusCodes.Status401Unauthorized, resultado.Problema!.Status);
        Assert.Equal("No autorizado", resultado.Problema.Title);
        Assert.Contains("Credenciales", resultado.Problema.Detail);
    }

    [Fact]
    public async Task InvokeAsync_KeyNotFound_Responde404()
    {
        // Act
        ResultadoMiddleware resultado = await EjecutarAsync(
            new KeyNotFoundException("No se encontró un turno con el ID 99."));

        // Assert
        Assert.Equal(StatusCodes.Status404NotFound, resultado.Contexto.Response.StatusCode);
        Assert.Equal("application/problem+json", resultado.Contexto.Response.ContentType);
        Assert.NotNull(resultado.Problema);
        Assert.Equal(StatusCodes.Status404NotFound, resultado.Problema!.Status);
        Assert.Equal("Recurso no encontrado", resultado.Problema.Title);
        Assert.Contains("99", resultado.Problema.Detail);
    }

    [Fact]
    public async Task InvokeAsync_ExcepcionNoControlada_Responde500SinExponerElDetalle()
    {
        // Act
        ResultadoMiddleware resultado = await EjecutarAsync(
            new Exception("detalle sensible que no debe exponerse"));

        // Assert
        Assert.Equal(StatusCodes.Status500InternalServerError, resultado.Contexto.Response.StatusCode);
        Assert.NotNull(resultado.Problema);
        Assert.Equal(StatusCodes.Status500InternalServerError, resultado.Problema!.Status);
        Assert.Equal("Ocurrió un error inesperado.", resultado.Problema.Detail);
        Assert.DoesNotContain("detalle sensible", resultado.Problema.Detail);
    }

    private sealed class ResultadoMiddleware
    {
        public ResultadoMiddleware(DefaultHttpContext contexto, ProblemDetails? problema)
        {
            Contexto = contexto;
            Problema = problema;
        }

        public DefaultHttpContext Contexto { get; }
        public ProblemDetails? Problema { get; }
    }
}
