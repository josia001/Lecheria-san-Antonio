using Lecheria.Application.Dtos;

namespace Lecheria.Application.Interfaces;

public interface IGenealogiaService
{
    Task<GenealogiaResResponse> ObtenerAsync(int id);
}
