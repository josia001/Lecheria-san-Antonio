using Lecheria.Application.DTOs.Alimentacion;
using Lecheria.Application.Interfaces.Alimentacion;
using Lecheria.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lecheria.Infrastructure.Services;

public class AlimentacionService : IAlimentacionService
{
    private readonly LecheriaDb _context;

    public AlimentacionService(LecheriaDb context)
    {
        _context = context;
    }

    // ==========================================
    // HU-06: REGISTRAR ALIMENTACIÓN
    // ==========================================

    public async Task<Alimentacion> RegistrarAsync(
        AlimentacionDto dto)
    {
        // Verificar que la res exista.
        var resExiste = await _context.Set<Res>()
            .AnyAsync(r => r.Id == dto.ResId);

        if (!resExiste)
            throw new KeyNotFoundException(
                "La res seleccionada no existe.");

        // Validar el tipo de alimento.
        string[] alimentosPermitidos =
        {
            "Pasto",
            "Heno",
            "Concentrado",
            "Ensilaje",
            "Suplemento",
            "Melaza"
        };

        var tipoAlimento = alimentosPermitidos
            .FirstOrDefault(a => string.Equals(
                a, dto.TipoAlimento?.Trim(),
                StringComparison.OrdinalIgnoreCase));

        if (tipoAlimento == null)
            throw new ArgumentException(
                "El tipo de alimento no es válido.");

        // Validar la cantidad.
        if (dto.Cantidad <= 0 ||
            dto.Cantidad > 999999.9999m ||
            decimal.Round(dto.Cantidad, 4) != dto.Cantidad)
            throw new ArgumentException(
                "La cantidad debe ser positiva y válida.");

        // Validar la unidad de medida.
        string[] unidadesPermitidas = { "kg", "lb", "g", "L" };

        var unidadMedida = unidadesPermitidas
            .FirstOrDefault(u => string.Equals(
                u, dto.UnidadMedida?.Trim(),
                StringComparison.OrdinalIgnoreCase));

        if (unidadMedida == null)
            throw new ArgumentException(
                "La unidad de medida no es válida.");

        // Validar la fecha.
        if (!dto.FechaSuministro.HasValue)
            throw new ArgumentException(
                "La fecha de suministro es obligatoria.");

        // Crear el registro de alimentación.
        var alimentacion = new Alimentacion
        {
            ResId = dto.ResId,
            TipoAlimento = tipoAlimento,
            Cantidad = dto.Cantidad,
            UnidadMedida = unidadMedida,
            FechaSuministro = dto.FechaSuministro.Value
        };

        // Guardar en la base de datos.
        _context.Alimentaciones.Add(alimentacion);

        await _context.SaveChangesAsync();

        return alimentacion;
    }

    // ==========================================
    // HU-07: CONSULTAR HISTORIAL DE ALIMENTACIÓN
    // ==========================================

    public async Task<List<HistorialAlimentacionDto>>
        ConsultarHistorialAsync(
            int resId,
            DateTime? fechaInicio = null,
            DateTime? fechaFin = null)
    {
        // Verificar que la res exista.
        var resExiste = await _context.Set<Res>()
            .AnyAsync(r => r.Id == resId);

        if (!resExiste)
        {
            throw new KeyNotFoundException(
                "La res seleccionada no existe.");
        }

        // Validar el período de consulta.
        if (fechaInicio.HasValue &&
            fechaFin.HasValue &&
            fechaInicio.Value.Date > fechaFin.Value.Date)
        {
            throw new ArgumentException(
                "La fecha inicial no puede ser mayor que la fecha final.");
        }

        // Consultar únicamente la alimentación de la res.
        var consulta = _context.Alimentaciones
            .AsNoTracking()
            .Where(a => a.ResId == resId);

        // Aplicar filtro por fecha inicial.
        if (fechaInicio.HasValue)
        {
            var inicio = fechaInicio.Value.Date;

            consulta = consulta.Where(
                a => a.FechaSuministro >= inicio);
        }

        // Aplicar filtro por fecha final.
        // Se incluye todo el día seleccionado.
        if (fechaFin.HasValue &&
            fechaFin.Value.Date < DateTime.MaxValue.Date)
        {
            var finExclusivo = fechaFin.Value.Date.AddDays(1);

            consulta = consulta.Where(
                a => a.FechaSuministro < finExclusivo);
        }

        // Ordenar cronológicamente y devolver los registros.
        var historial = await consulta
            .OrderBy(a => a.FechaSuministro)
            .ThenBy(a => a.Id)
            .Select(a => new HistorialAlimentacionDto
            {
                Id = a.Id,
                ResId = a.ResId,
                TipoAlimento = a.TipoAlimento,
                Cantidad = a.Cantidad,
                UnidadMedida = a.UnidadMedida,
                FechaSuministro = a.FechaSuministro
            })
            .ToListAsync();

        return historial;
    }
}