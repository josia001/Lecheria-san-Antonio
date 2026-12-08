using Lecheria.Application.DTOs.Ordeno;

namespace Lecheria.Application.Interfaces;

/// <summary>
/// Contrato del servicio de ordeño y producción de leche.
/// HU-14: Registrar una jornada de ordeño.
/// HU-15: Consultar producción de leche por período.
/// </summary>
public interface IOrdenoService
{
    /// <summary>
    /// HU-14: Registra una jornada de ordeño.
    /// </summary>
    Task<OrdenoRespuestaDto> RegistrarAsync(
        RegistrarOrdenoDto dto);

    /// <summary>
    /// HU-15: Consulta la producción de leche por animal,
    /// fechas y agrupación por día, semana o mes.
    /// </summary>
    Task<ResumenProduccionDto> ConsultarResumenAsync(
        ConsultaProduccionDto dto);
}