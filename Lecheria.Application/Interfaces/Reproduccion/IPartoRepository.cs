using Lecheria.Domain.Entities;

namespace Lecheria.Application.Interfaces;

public interface IPartoRepository
{
    Task RegistrarAsync(Parto parto);
    Task<Parto?> ObtenerAsync(int madreId, int id);
}
