using System;
using System.Collections.Generic;

namespace Lecheria.Application.DTOs.Finanzas;

/// <summary>
/// Reporte general de producción de leche
/// y ventas por período.
/// HU-20.
/// </summary>
public class ReporteProduccionVentasDto
{
    public DateOnly FechaInicio { get; set; }

    public DateOnly FechaFin { get; set; }

    public decimal TotalLitros { get; set; }

    public int TotalJornadas { get; set; }

    public decimal TotalVentas { get; set; }

    public int CantidadVentas { get; set; }

    public List<DetalleReporteDto> Detalle { get; set; } = new();
}