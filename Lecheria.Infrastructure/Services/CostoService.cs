using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Lecheria.Application.DTOs.Finanzas;
using Lecheria.Application.Interfaces;
using Lecheria.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lecheria.Infrastructure.Services;

/// <summary>
/// Servicio de costos de producción.
/// HU-17: Registrar y consultar costos de producción.
/// </summary>
public class CostoService : ICostoService
{
    private readonly LecheriaDb _context;

    public CostoService(LecheriaDb context)
    {
        _context = context;
    }

    // ==========================================
    // HU-17: REGISTRAR COSTO DE PRODUCCIÓN
    // ==========================================

    public async Task<CostoRespuestaDto> RegistrarAsync(
        RegistrarCostoDto dto)
    {
        // VALIDAR FECHA

        if (!dto.Fecha.HasValue ||
            dto.Fecha.Value == default)
        {
            throw new ArgumentException(
                "La fecha del costo es obligatoria y debe ser válida.");
        }

        // VALIDAR CONCEPTO

        if (string.IsNullOrWhiteSpace(dto.Concepto))
        {
            throw new ArgumentException(
                "El concepto del costo es obligatorio.");
        }

        // VALIDAR IMPORTE

        if (!dto.Importe.HasValue)
        {
            throw new ArgumentException(
                "El importe del costo es obligatorio.");
        }

        if (dto.Importe.Value < 0)
        {
            throw new ArgumentException(
                "El importe no puede ser negativo.");
        }

        // VALIDAR LÍMITE DECIMAL(18,4)

        if (dto.Importe.Value > 99999999999999.9999m)
        {
            throw new ArgumentException(
                "El importe supera el límite permitido.");
        }

        // VALIDAR PRECISIÓN MONETARIA

        if (decimal.Round(dto.Importe.Value, 4) !=
            dto.Importe.Value)
        {
            throw new ArgumentException(
                "El importe admite un máximo de cuatro decimales.");
        }

        // CREAR COSTO DE PRODUCCIÓN

        var costo = new Costo
        {
            Fecha = dto.Fecha.Value,
            Concepto = dto.Concepto.Trim(),
            Importe = dto.Importe.Value
        };

        // GUARDAR EN SQL SERVER

        _context.Set<Costo>().Add(costo);

        await _context.SaveChangesAsync();

        // DEVOLVER COSTO REGISTRADO

        return new CostoRespuestaDto
        {
            Id = costo.Id,
            Fecha = costo.Fecha,
            Concepto = costo.Concepto,
            Importe = costo.Importe
        };
    }

    // ==========================================
    // HU-17: CONSULTAR COSTOS DE PRODUCCIÓN
    // ==========================================

    public async Task<List<CostoRespuestaDto>> ConsultarAsync(
        DateTime? fechaInicio = null,
        DateTime? fechaFin = null)
    {
        // VALIDAR RANGO DE FECHAS

        if (fechaInicio.HasValue &&
            fechaFin.HasValue &&
            fechaInicio.Value.Date > fechaFin.Value.Date)
        {
            throw new ArgumentException(
                "La fecha inicial no puede ser mayor que la fecha final.");
        }

        // PREPARAR CONSULTA

        var consulta = _context.Set<Costo>()
            .AsNoTracking()
            .AsQueryable();

        // FILTRAR POR FECHA INICIAL

        if (fechaInicio.HasValue)
        {
            var inicio = fechaInicio.Value.Date;

            consulta = consulta.Where(
                c => c.Fecha >= inicio);
        }

        // FILTRAR POR FECHA FINAL

        if (fechaFin.HasValue &&
            fechaFin.Value.Date < DateTime.MaxValue.Date)
        {
            var finExclusivo =
                fechaFin.Value.Date.AddDays(1);

            consulta = consulta.Where(
                c => c.Fecha < finExclusivo);
        }

        // DEVOLVER COSTOS ORDENADOS

        return await consulta
            .OrderBy(c => c.Fecha)
            .ThenBy(c => c.Id)
            .Select(c => new CostoRespuestaDto
            {
                Id = c.Id,
                Fecha = c.Fecha,
                Concepto = c.Concepto,
                Importe = c.Importe
            })
            .ToListAsync();
    }
}