using System;
using System.Threading.Tasks;
using Lecheria.Application.DTOs.Finanzas;

namespace Lecheria.Application.Interfaces;

/// <summary>
/// Contrato del servicio de reportes de producción y ventas.
/// HU-20: Generar reportes de producción y ventas por período.
/// </summary>
public interface IReporteProduccionVentasService
{
    /// <summary>
    /// Consulta los totales de producción de leche
    /// y ventas dentro del período seleccionado.
    /// </summary>
    Task<ReporteProduccionVentasDto> ConsultarAsync(
        DateOnly fechaInicio,
        DateOnly fechaFin);
}