namespace ProyectoOdontologia.CapaAplicacion.ServiciosAplicacion;

using global::CapaAplicacion.Interfaces;
using global::CapaAplicacion.Mappers;
using global::ProyectoOdontologia.CapaAplicacion.DtosInput;
using global::ProyectoOdontologia.CapaAplicacion.DtosOutput;
using global::CapaDominio.Entidades;
using CapaDominio.Excepciones;
using ProyectoOdontologia.CapaAplicacion.Excepciones;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

public class TratamientoService : ITratamientoService
{
    private readonly IRepositorioTratamiento _repositorioTratamiento;
    private readonly IRepositorioInsumos _repositorioInsumos;
    private readonly IUnitOfWork _unitOfWork;

    public TratamientoService(
        IRepositorioTratamiento repositorioTratamiento,
        IRepositorioInsumos repositorioInsumos,
        IUnitOfWork unitOfWork)
    {
        _repositorioTratamiento = repositorioTratamiento;
        _repositorioInsumos = repositorioInsumos;
        _unitOfWork = unitOfWork;
    }

    public async Task RegistrarTratamientoAsync(TratamientoDtoInput tratamiento)
    {
        ValidarDatosTratamiento(tratamiento);

        bool transaccionPropia = !_unitOfWork.TransaccionActiva;

        if (transaccionPropia)
            await _unitOfWork.BeginTransactionAsync();

        try
        {
            List<TratamientoInsumo> relaciones = await CrearRelacionesAsync(
                0,
                tratamiento.TratamientoInsumo);

            Tratamiento nuevoTratamiento = new Tratamiento(
                0,
                tratamiento.Descripcion,
                tratamiento.Costo,
                relaciones,
                TimeSpan.FromMinutes(tratamiento.DuracionMinutos));

            await _repositorioTratamiento.AgregarTratamiento(nuevoTratamiento);

            if (transaccionPropia)
                await _unitOfWork.CommitAsync();
        }
        catch
        {
            if (transaccionPropia)
                await _unitOfWork.RollbackAsync();

            throw;
        }
    }

    public async Task<IEnumerable<TratamientoDtoOutput>> ObtenerTodosLosTratamientosAsync()
    {
        IEnumerable<Tratamiento> tratamientos = await _repositorioTratamiento.ObtenerTodos();
        List<Tratamiento> listaTratamientos = new List<Tratamiento>();

        foreach (Tratamiento tratamiento in tratamientos)
        {
            listaTratamientos.Add(tratamiento);
        }

        return TratamientoMapper.MapMany(listaTratamientos);
    }

    public async Task<TratamientoDtoOutput> ObtenerTratamientoPorIdAsync(int id)
    {
        Tratamiento? tratamiento = await _repositorioTratamiento.ObtenerTratamientoPorId(id);

        if (tratamiento == null)
        {
            throw new RecursoNoEncontradoException(id);
        }

        return TratamientoMapper.Map(tratamiento);
    }

    public async Task<List<TratamientoDtoOutput>> BuscarTratamientosAsync(string criterio)
    {
        List<Tratamiento> tratamientos = await _repositorioTratamiento.BuscarTratamientos(criterio);
        return TratamientoMapper.MapMany(tratamientos);
    }

    public async Task ActualizarTratamientoAsync(int id, TratamientoDtoInput tratamientoEditado)
    {
        ValidarDatosTratamiento(tratamientoEditado);

        bool transaccionPropia = !_unitOfWork.TransaccionActiva;

        if (transaccionPropia)
            await _unitOfWork.BeginTransactionAsync();

        try
        {
            Tratamiento? existente = await _repositorioTratamiento.ObtenerTratamientoPorId(id);

            if (existente == null)
            {
                throw new RecursoNoEncontradoException(id);
            }

            List<TratamientoInsumo> relaciones = await CrearRelacionesAsync(id, tratamientoEditado.TratamientoInsumo);

            Tratamiento tratamientoModificado = new Tratamiento(
                id,
                tratamientoEditado.Descripcion,
                tratamientoEditado.Costo,
                relaciones,
                TimeSpan.FromMinutes(tratamientoEditado.DuracionMinutos));

            await _repositorioTratamiento.ActualizarTratamiento(tratamientoModificado);

            if (transaccionPropia)
                await _unitOfWork.CommitAsync();
        }
        catch
        {
            if (transaccionPropia)
                await _unitOfWork.RollbackAsync();

            throw;
        }
    }

    public async Task<bool> EliminarTratamientoAsync(int id)
    {
        bool transaccionPropia = !_unitOfWork.TransaccionActiva;

        if (transaccionPropia)
            await _unitOfWork.BeginTransactionAsync();

        try
        {
            Tratamiento? existente = await _repositorioTratamiento.ObtenerTratamientoPorId(id);

            if (existente == null)
            {
                throw new RecursoNoEncontradoException(id);
            }

            bool eliminado = await _repositorioTratamiento.EliminarTratamiento(id);

            if (!eliminado)
            {
                throw new RecursoNoEncontradoException(id);
            }

            if (transaccionPropia)
                await _unitOfWork.CommitAsync();

            return true;
        }
        catch
        {
            if (transaccionPropia)
                await _unitOfWork.RollbackAsync();

            throw;
        }
    }

    public async Task ConsumirInsumosAsync(int tratamientoId, CancellationToken cancellationToken = default)
    {
        if (tratamientoId <= 0)
        {
            throw new RecursoNoEncontradoException(tratamientoId);
        }

        bool transaccionPropia = !_unitOfWork.TransaccionActiva;

        if (transaccionPropia)
            await _unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            Tratamiento? tratamiento = await _repositorioTratamiento.ObtenerPorIdConInsumosAsync(
                tratamientoId,
                cancellationToken);

            if (tratamiento == null)
            {
                throw new RecursoNoEncontradoException(tratamientoId);
            }

            List<Insumo> insumosAfectados = new List<Insumo>();
            List<int> cantidades = new List<int>();

            foreach (TratamientoInsumo detalle in tratamiento.InsumosRequeridos)
            {
                Insumo? insumo = await _repositorioInsumos.ObtenerInsumoPorId(detalle.InsumoId);

                if (insumo == null)
                {
                    throw new RecursoNoEncontradoException(detalle.InsumoId);
                }

                int disponible = insumo.StockDisponible();

                if (disponible < detalle.CantidadUsada)
                {
                throw new ConflictoNegocioException(
                    $"Stock insuficiente: insumo {detalle.InsumoId}, se requieren {detalle.CantidadUsada}, disponibles {disponible}");
                }

                insumosAfectados.Add(insumo);
                cantidades.Add(detalle.CantidadUsada);
            }

            for (int indice = 0; indice < insumosAfectados.Count; indice++)
            {
                try
                {
                    insumosAfectados[indice].DescontarStock(cantidades[indice]);
                }
                catch (DomainException ex)
                {
                    throw TraductorExcepcionesDominio.Traducir(ex);
                }

                await _repositorioInsumos.ActualizarInsumo(insumosAfectados[indice]);
            }

            if (transaccionPropia)
                await _unitOfWork.CommitAsync(cancellationToken);
        }
        catch
        {
            if (transaccionPropia)
                await _unitOfWork.RollbackAsync();

            throw;
        }
    }

    private static void ValidarDatosTratamiento(TratamientoDtoInput tratamiento)
    {
        if (tratamiento == null)
        {
            throw new ArgumentNullException(nameof(tratamiento));
        }

        if (string.IsNullOrWhiteSpace(tratamiento.Descripcion))
        {
            throw new ArgumentException("La descripción del tratamiento no puede estar vacía.");
        }

        if (tratamiento.Costo < 0)
        {
            throw new ArgumentException("El costo no puede ser negativo.");
        }

        if (tratamiento.DuracionMinutos <= 0)
        {
            throw new ArgumentException("La duración del tratamiento debe ser mayor a cero.");
        }

        if (tratamiento.TratamientoInsumo == null)
        {
            throw new ArgumentException("Debe incluir al menos un insumo en el tratamiento.");
        }

        int cantidadInsumos = 0;

        foreach (InsumoRequeridoDtoInput item in tratamiento.TratamientoInsumo)
        {
            cantidadInsumos++;
        }

        if (cantidadInsumos == 0)
        {
            throw new ArgumentException("Debe incluir al menos un insumo en el tratamiento.");
        }
    }

    private async Task<List<TratamientoInsumo>> CrearRelacionesAsync(
        int tratamientoId,
        List<InsumoRequeridoDtoInput> insumosRequeridos)
    {
        List<TratamientoInsumo> relaciones = new List<TratamientoInsumo>();

        foreach (InsumoRequeridoDtoInput item in insumosRequeridos)
        {
            if (item.InsumoId <= 0)
            {
                throw new ArgumentException("El ID del insumo debe ser mayor a cero.");
            }

            if (item.CantidadUsada <= 0)
            {
                throw new ArgumentException("La cantidad usada debe ser mayor a cero.");
            }

            Insumo? insumo = await _repositorioInsumos.ObtenerInsumoPorId(item.InsumoId);

            if (insumo == null)
            {
                throw new RecursoNoEncontradoException(item.InsumoId);
            }

            relaciones.Add(new TratamientoInsumo(tratamientoId, item.InsumoId, item.CantidadUsada));
        }

        return relaciones;
    }

}
