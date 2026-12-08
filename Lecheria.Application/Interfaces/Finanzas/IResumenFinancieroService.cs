using Lecheria.Application.Dtos;

namespace Lecheria.Application.Interfaces;

public interface IResumenFinancieroService
{
    Task<ResumenFinancieroResponse> ConsultarAsync(DateOnly desde, DateOnly hasta);
}
