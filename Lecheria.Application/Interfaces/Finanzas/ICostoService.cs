using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Lecheria.Application.DTOs.Finanzas;

namespace Lecheria.Application.Interfaces;

/// <summary>
/// Contrato del servicio de costos de producción.
/// HU-17: Registrar y consultar costos de producción.
/// </summary>
public interface ICostoService
{
    /// <summary>
    /// Registra un costo de producción.
    /// </summary>
    Task<CostoRespuestaDto> RegistrarAsync(
        RegistrarCostoDto dto);

    /// <summary>
    /// Consulta los costos registrados
    /// y permite filtrarlos por período.
    /// </summary>
    Task<List<CostoRespuestaDto>> ConsultarAsync(
        DateTime? fechaInicio = null,
        DateTime? fechaFin = null);
}