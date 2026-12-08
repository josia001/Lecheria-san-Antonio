using System.Globalization;
using Lecheria.Application.DTOs.Ordeno;
using Lecheria.Application.Interfaces;
using Lecheria.Domain.Entities;
using Lecheria.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Lecheria.Infrastructure.Services;

/// <summary>
/// Servicio de ordeño y producción de leche.
/// HU-14: Registrar una jornada de ordeño.
/// HU-15: Consultar producción de leche por período.
/// </summary>
public class OrdenoService : IOrdenoService
{
    private readonly LecheriaDb _context;

    public OrdenoService(LecheriaDb context)
    {
        _context = context;
    }

    // ==========================================
    // REGISTRAR JORNADA DE ORDEÑO
    // HU-14
    // ==========================================

    public async Task<OrdenoRespuestaDto> RegistrarAsync(
        RegistrarOrdenoDto dto)
    {
        // VALIDAR IDENTIFICADOR DE LA RES

        if (dto.ResId <= 0)
        {
            throw new ArgumentException(
                "Debe seleccionar una res válida.");
        }

        // VERIFICAR QUE LA RES EXISTA

        var res = await _context.Set<Res>()
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == dto.ResId);

        if (res == null)
        {
            throw new KeyNotFoundException(
                "La res indicada no existe.");
        }

        // VALIDAR QUE LA RES SEA HEMBRA

        if (res.Sexo != Sexo.Hembra)
        {
            throw new ArgumentException(
                "Solo se puede registrar producción de leche de una vaca.");
        }

        // VALIDAR FECHA Y HORA DEL ORDEÑO

        if (!dto.FechaOrdeno.HasValue ||
            dto.FechaOrdeno.Value == default)
        {
            throw new ArgumentException(
                "La fecha y hora del ordeño son obligatorias.");
        }

        // VALIDAR CANTIDAD DE LECHE

        if (dto.CantidadLitros <= 0)
        {
            throw new ArgumentException(
                "La cantidad de leche debe ser mayor que cero.");
        }

        if (dto.CantidadLitros > 99999999999999.9999m)
        {
            throw new ArgumentException(
                "La cantidad de leche supera el límite permitido.");
        }

        if (decimal.Round(dto.CantidadLitros, 4) !=
            dto.CantidadLitros)
        {
            throw new ArgumentException(
                "La cantidad de leche admite un máximo de cuatro decimales.");
        }

        // CREAR REGISTRO DE ORDEÑO

        var ordeno = new Ordeno
        {
            ResId = dto.ResId,
            FechaOrdeno = dto.FechaOrdeno.Value,
            CantidadLitros = dto.CantidadLitros
        };

        // GUARDAR PRODUCCIÓN EN LA BASE DE DATOS

        _context.Ordenos.Add(ordeno);

        await _context.SaveChangesAsync();

        // DEVOLVER INFORMACIÓN REGISTRADA

        return new OrdenoRespuestaDto
        {
            Id = ordeno.Id,
            ResId = ordeno.ResId,
            CodigoRes = res.Codigo,
            FechaOrdeno = ordeno.FechaOrdeno,
            CantidadLitros = ordeno.CantidadLitros
        };
    }

    // ==========================================
    // CONSULTAR PRODUCCIÓN DE LECHE
    // HU-15
    // ==========================================

    public async Task<ResumenProduccionDto> ConsultarResumenAsync(
        ConsultaProduccionDto dto)
    {
        // ==========================================
        // VALIDAR FILTROS
        // ==========================================

        if (dto.ResId.HasValue && dto.ResId.Value <= 0)
        {
            throw new ArgumentException(
                "El identificador de la res debe ser mayor que cero.");
        }

        if (dto.FechaInicio.HasValue &&
            dto.FechaFin.HasValue &&
            dto.FechaInicio.Value.Date > dto.FechaFin.Value.Date)
        {
            throw new ArgumentException(
                "La fecha inicial no puede ser mayor que la fecha final.");
        }

        // ==========================================
        // VALIDAR TIPO DE AGRUPACIÓN
        // ==========================================

        var agrupacion = string.IsNullOrWhiteSpace(dto.AgruparPor)
            ? "dia"
            : dto.AgruparPor.Trim().ToLowerInvariant();

        if (agrupacion == "día")
        {
            agrupacion = "dia";
        }

        if (agrupacion != "dia" &&
            agrupacion != "semana" &&
            agrupacion != "mes")
        {
            throw new ArgumentException(
                "La agrupación debe ser dia, semana o mes.");
        }

        // ==========================================
        // PREPARAR CONSULTA
        // ==========================================

        var consulta = _context.Ordenos
            .AsNoTracking()
            .AsQueryable();

        // ==========================================
        // FILTRAR POR IDENTIFICADOR DEL ANIMAL
        // ==========================================

        if (dto.ResId.HasValue)
        {
            consulta = consulta.Where(
                o => o.ResId == dto.ResId.Value);
        }

        // ==========================================
        // FILTRAR POR FECHA INICIAL
        // ==========================================

        if (dto.FechaInicio.HasValue)
        {
            var fechaInicio = dto.FechaInicio.Value.Date;

            consulta = consulta.Where(
                o => o.FechaOrdeno >= fechaInicio);
        }

        // ==========================================
        // FILTRAR POR FECHA FINAL
        // INCLUYE TODO EL DÍA SELECCIONADO
        // ==========================================

        if (dto.FechaFin.HasValue &&
            dto.FechaFin.Value.Date < DateTime.MaxValue.Date)
        {
            var fechaFinExclusiva =
                dto.FechaFin.Value.Date.AddDays(1);

            consulta = consulta.Where(
                o => o.FechaOrdeno < fechaFinExclusiva);
        }

        // ==========================================
        // OBTENER REGISTROS AGRUPADOS POR FECHA
        // ==========================================

        var registros = await consulta
            .GroupBy(o => o.FechaOrdeno.Date)
            .Select(g => new
            {
                Fecha = g.Key,
                TotalJornadas = g.Count(),
                TotalLitros = g.Sum(o => o.CantidadLitros)
            })
            .OrderBy(r => r.Fecha)
            .ToListAsync();

        // ==========================================
        // AGRUPAR POR DÍA, SEMANA O MES
        // ==========================================

        var resumen = registros
            .GroupBy(r => ObtenerInicioPeriodo(
                r.Fecha, agrupacion))
            .OrderBy(g => g.Key)
            .Select(g => new PeriodoProduccionDto
            {
                Periodo = FormatearPeriodo(
                    g.Key, agrupacion),

                TotalJornadas = g.Sum(
                    r => r.TotalJornadas),

                TotalLitros = g.Sum(
                    r => r.TotalLitros)
            })
            .ToList();

        // ==========================================
        // DEVOLVER RESUMEN GENERAL
        // ==========================================

        return new ResumenProduccionDto
        {
            ResId = dto.ResId,

            FechaInicio = dto.FechaInicio?.Date,

            FechaFin = dto.FechaFin?.Date,

            AgruparPor = agrupacion,

            TotalJornadas = registros.Sum(
                r => r.TotalJornadas),

            TotalLitros = registros.Sum(
                r => r.TotalLitros),

            Resumen = resumen
        };
    }

    // ==========================================
    // OBTENER FECHA INICIAL DEL PERÍODO
    // ==========================================

    private static DateTime ObtenerInicioPeriodo(
        DateTime fecha,
        string agrupacion)
    {
        return agrupacion switch
        {
            "dia" => fecha.Date,

            "semana" => fecha.Date.AddDays(
                -(((int)fecha.DayOfWeek + 6) % 7)),

            "mes" => new DateTime(
                fecha.Year,
                fecha.Month,
                1),

            _ => fecha.Date
        };
    }

    // ==========================================
    // FORMATEAR PERÍODO PARA RESPUESTA JSON
    // ==========================================

    private static string FormatearPeriodo(
        DateTime fecha,
        string agrupacion)
    {
        return agrupacion switch
        {
            "dia" => fecha.ToString(
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture),

            "semana" =>
                $"{ISOWeek.GetYear(fecha):D4}-W" +
                $"{ISOWeek.GetWeekOfYear(fecha):D2}",

            "mes" => fecha.ToString(
                "yyyy-MM",
                CultureInfo.InvariantCulture),

            _ => fecha.ToString(
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture)
        };
    }
}