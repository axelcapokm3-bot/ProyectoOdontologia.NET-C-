namespace ProyectoOdontologia.CapaAplicacion.ServiciosAplicacion;

using global::CapaAplicacion.Interfaces;
using global::CapaAplicacion.Mappers;
using global::ProyectoOdontologia.CapaAplicacion.DtosInput;
using global::ProyectoOdontologia.CapaAplicacion.DtosOutput;
using CapaDominio.Entidades;
using CapaDominio.Excepciones;
using ProyectoOdontologia.CapaAplicacion.Excepciones;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

public class InsumosService : IInsumosService
{
    private readonly IRepositorioInsumos _repositorioInsumos;
    private readonly IUnitOfWork _unitOfWork;

    public InsumosService(IRepositorioInsumos repositorioInsumos, IUnitOfWork unitOfWork)
    {
        _repositorioInsumos = repositorioInsumos;
        _unitOfWork = unitOfWork;
    }

    public async Task RegistrarInsumoAsync(InsumoDtosInput insumo)
    {
        if (!ValidadorNombre(insumo))
        {
            throw new ArgumentException("El nombre del insumo contiene caracteres no válidos o está vacío.");
        }

        bool transaccionPropia = !_unitOfWork.TransaccionActiva;

        if (transaccionPropia)
            await _unitOfWork.BeginTransactionAsync();

        try
        {
            Insumo nuevoInsumo = new Insumo(
                0,
                insumo.Nombre,
                InsumoMapper.ConvertirCategoria(insumo.Categoria),
                insumo.Stock);

            await _repositorioInsumos.AgregarInsumo(nuevoInsumo);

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

    public async Task<IEnumerable<InsumoDtosOutput>> ObtenerTodosLosInsumosAsync()
    {
        IEnumerable<Insumo> insumos = await _repositorioInsumos.ObtenerTodos();
        List<Insumo> listaInsumos = new List<Insumo>();

        foreach (Insumo insumo in insumos)
        {
            listaInsumos.Add(insumo);
        }

        return InsumoMapper.MapMany(listaInsumos);
    }

    public async Task<InsumoDtosOutput> ObtenerInsumoPorIdAsync(int id)
    {
        Insumo? insumo = await _repositorioInsumos.ObtenerInsumoPorId(id);

        if (insumo == null)
        {
            throw new RecursoNoEncontradoException(id);
        }

        return InsumoMapper.Map(insumo);
    }

    public async Task<List<InsumoDtosOutput>> BuscarInsumosAsync(string criterio)
    {
        List<Insumo> insumos = await _repositorioInsumos.BuscarInsumos(criterio);
        return InsumoMapper.MapMany(insumos);
    }

    public async Task ActualizarInsumoAsync(int id, InsumoDtosInput insumoEditado)
    {
        if (!ValidadorNombre(insumoEditado))
        {
            throw new ArgumentException("El nombre del insumo contiene caracteres no válidos o está vacío.");
        }

        bool transaccionPropia = !_unitOfWork.TransaccionActiva;

        if (transaccionPropia)
            await _unitOfWork.BeginTransactionAsync();

        try
        {
            Insumo? insumo = await _repositorioInsumos.ObtenerInsumoPorId(id);

            if (insumo == null)
            {
                throw new RecursoNoEncontradoException(id);
            }

            try
            {
                insumo.Actualizar(
                    insumoEditado.Nombre,
                    InsumoMapper.ConvertirCategoria(insumoEditado.Categoria),
                    insumoEditado.Stock,
                    insumo.StockReservado);
            }
            catch (DomainException ex)
            {
                throw TraductorExcepcionesDominio.Traducir(ex);
            }

            await _repositorioInsumos.ActualizarInsumo(insumo);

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

    public async Task<bool> EliminarInsumoAsync(int id)
    {
        bool transaccionPropia = !_unitOfWork.TransaccionActiva;

        if (transaccionPropia)
            await _unitOfWork.BeginTransactionAsync();

        try
        {
            Insumo? insumo = await _repositorioInsumos.ObtenerInsumoPorId(id);

            if (insumo == null)
            {
                throw new RecursoNoEncontradoException(id);
            }

            bool eliminado = await _repositorioInsumos.EliminarInsumo(id);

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

    public bool ValidadorNombre(InsumoDtosInput insumo)
    {
        if (insumo == null || string.IsNullOrWhiteSpace(insumo.Nombre))
        {
            return false;
        }

        foreach (char caracter in insumo.Nombre)
        {
            if (char.IsLetterOrDigit(caracter) || char.IsWhiteSpace(caracter))
            {
                continue;
            }

            if (caracter == '-' || caracter == '(' || caracter == ')' || caracter == '.' || caracter == '/' || caracter == '%')
            {
                continue;
            }

            return false;
        }

        return true;
    }

}
