using Lecheria.Application.DTOs.Ordeno;

namespace Lecheria.Application.Interfaces;

/// <summary>
/// Contrato del servicio de ordeño y producción de leche.
/// HU-14: Registrar una jornada de ordeño.
/// </summary>
public interface IOrdenoService
{
    Task<OrdenoRespuestaDto> RegistrarAsync(
        RegistrarOrdenoDto dto);
}