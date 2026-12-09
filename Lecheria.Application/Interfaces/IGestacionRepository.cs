using Lecheria.Domain.Entities;

namespace Lecheria.Application.Interfaces;

public interface IGestacionRepository
{
    Task<Gestacion?> ObtenerAsync(int id);
    Task<List<Gestacion>> HistorialAsync(int madreId);
    void Agregar(Gestacion gestacion);
    Task GuardarAsync();
}
