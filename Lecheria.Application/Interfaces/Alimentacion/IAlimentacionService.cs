using Lecheria.Application.DTOs.Alimentacion;

namespace Lecheria.Application.Interfaces.Alimentacion;

public interface IAlimentacionService
{
    // HU-06: Registrar alimentación.
    Task<Lecheria.Domain.Entities.Alimentacion> RegistrarAsync(
        AlimentacionDto dto);

    // HU-07: Consultar historial de alimentación.
    Task<List<HistorialAlimentacionDto>> ConsultarHistorialAsync(
        int resId,
        DateTime? fechaInicio = null,
        DateTime? fechaFin = null);
}