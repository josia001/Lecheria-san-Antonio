using Lecheria.Application.Dtos;
using Lecheria.Application.Exception;
using Lecheria.Application.Interfaces;
using Lecheria.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lecheria.Infrastructure.Services;

public class ResumenFinancieroService(LecheriaDb db) : IResumenFinancieroService
{
    public async Task<ResumenFinancieroResponse> ConsultarAsync(DateOnly desde, DateOnly hasta)
    {
        if (desde == default || hasta == default)
            throw new AppException("Indique las fechas inicial y final del período.");
        if (desde > hasta)
            throw new AppException("La fecha inicial no puede ser posterior a la fecha final.");

        var inicio = desde.ToDateTime(TimeOnly.MinValue);
        var fin = hasta.ToDateTime(TimeOnly.MinValue);
        var ventas = db.Set<Venta>().AsNoTracking()
            .Where(venta => venta.Fecha >= inicio && venta.Fecha.Date <= fin)
            .Select(venta => new
            {
                Ventas = venta.Importe,
                Costos = 0m,
                CantidadVentas = 1,
                CantidadCostos = 0
            });
        var costos = db.Set<Costo>().AsNoTracking()
            .Where(costo => costo.Fecha >= inicio && costo.Fecha.Date <= fin)
            .Select(costo => new
            {
                Ventas = 0m,
                Costos = costo.Importe,
                CantidadVentas = 0,
                CantidadCostos = 1
            });

        // Una sola consulta reúne ambos tipos de movimiento y calcula el período completo.
        var totales = await ventas.Concat(costos)
            .GroupBy(movimiento => 1)
            .Select(grupo => new
            {
                Ventas = grupo.Sum(movimiento => movimiento.Ventas),
                Costos = grupo.Sum(movimiento => movimiento.Costos),
                CantidadVentas = grupo.Sum(movimiento => movimiento.CantidadVentas),
                CantidadCostos = grupo.Sum(movimiento => movimiento.CantidadCostos)
            })
            .SingleOrDefaultAsync();

        var totalVentas = totales?.Ventas ?? 0m;
        var totalCostos = totales?.Costos ?? 0m;
        return new ResumenFinancieroResponse(desde, hasta, totalVentas, totalCostos,
            totalVentas - totalCostos, totales?.CantidadVentas ?? 0, totales?.CantidadCostos ?? 0);
    }
}
