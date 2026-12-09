using System;

namespace Lecheria.Application.DTOs.Finanzas;

/// <summary>
/// Detalle diario de producción de leche y ventas.
/// HU-20.
/// </summary>
public class DetalleReporteDto
{
    public DateOnly Fecha { get; set; }

    public decimal LitrosProducidos { get; set; }

    public int CantidadJornadas { get; set; }

    public decimal ImporteVentas { get; set; }

    public int CantidadVentas { get; set; }
}