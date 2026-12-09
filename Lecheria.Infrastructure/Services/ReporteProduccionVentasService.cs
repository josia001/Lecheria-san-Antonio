using System;
using System.Linq;
using System.Threading.Tasks;
using Lecheria.Application.DTOs.Finanzas;
using Lecheria.Application.Exception;
using Lecheria.Application.Interfaces;
using Lecheria.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lecheria.Infrastructure.Services;

/// <summary>
/// HU-20: Generar reportes de producción de leche
/// y ventas por período.
/// </summary>
public class ReporteProduccionVentasService(LecheriaDb db)
    : IReporteProduccionVentasService
{
    public async Task<ReporteProduccionVentasDto> ConsultarAsync(
        DateOnly fechaInicio,
        DateOnly fechaFin)
    {
        // Validar que ambas fechas sean proporcionadas.
        if (fechaInicio == default || fechaFin == default)
        {
            throw new AppException(
                "Debe indicar la fecha inicial y la fecha final.");
        }

        // Validar el orden cronológico del período.
        if (fechaInicio > fechaFin)
        {
            throw new AppException(
                "La fecha inicial no puede ser posterior a la fecha final.");
        }

        var inicio = fechaInicio.ToDateTime(TimeOnly.MinValue);
        var fin = fechaFin.ToDateTime(TimeOnly.MaxValue);

        // Consultar la producción de leche agrupada por día.
        var producciones = await db.Set<Ordeno>()
            .AsNoTracking()
            .Where(o => o.FechaOrdeno >= inicio
                     && o.FechaOrdeno <= fin)
            .GroupBy(o => o.FechaOrdeno.Date)
            .Select(g => new
            {
                Fecha = g.Key,
                Litros = g.Sum(o => o.CantidadLitros),
                Jornadas = g.Count()
            })
            .ToListAsync();

        // Consultar las ventas agrupadas por día.
        var ventas = await db.Set<Venta>()
            .AsNoTracking()
            .Where(v => v.Fecha >= inicio
                     && v.Fecha <= fin)
            .GroupBy(v => v.Fecha.Date)
            .Select(g => new
            {
                Fecha = g.Key,
                Importe = g.Sum(v => v.Importe),
                Cantidad = g.Count()
            })
            .ToListAsync();

        // Obtener todas las fechas con producción o ventas.
        var fechas = producciones
            .Select(p => p.Fecha)
            .Union(ventas.Select(v => v.Fecha))
            .OrderBy(f => f)
            .ToList();

        var produccionesPorFecha =
            producciones.ToDictionary(p => p.Fecha);

        var ventasPorFecha =
            ventas.ToDictionary(v => v.Fecha);

        // Construir el detalle diario del reporte.
        var detalle = fechas.Select(fecha =>
        {
            produccionesPorFecha.TryGetValue(
                fecha, out var produccion);

            ventasPorFecha.TryGetValue(
                fecha, out var venta);

            return new DetalleReporteDto
            {
                Fecha = DateOnly.FromDateTime(fecha),
                LitrosProducidos = produccion?.Litros ?? 0m,
                CantidadJornadas = produccion?.Jornadas ?? 0,
                ImporteVentas = venta?.Importe ?? 0m,
                CantidadVentas = venta?.Cantidad ?? 0
            };
        }).ToList();

        // Construir el reporte general del período.
        return new ReporteProduccionVentasDto
        {
            FechaInicio = fechaInicio,
            FechaFin = fechaFin,
            TotalLitros = detalle.Sum(d => d.LitrosProducidos),
            TotalJornadas = detalle.Sum(d => d.CantidadJornadas),
            TotalVentas = detalle.Sum(d => d.ImporteVentas),
            CantidadVentas = detalle.Sum(d => d.CantidadVentas),
            Detalle = detalle
        };
    }
}