using Lecheria.Application.Exception;
using Lecheria.Application.Interfaces;
using Lecheria.Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Lecheria.Infrastructure;

public class PartoRepositorio(LecheriaDb db) : IPartoRepository
{
    public async Task RegistrarAsync(Parto parto)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync();
        db.Set<Parto>().Add(parto);
        try
        {
            await db.SaveChangesAsync();
            await transaccion.CommitAsync();
        }
        catch (DbUpdateException error) when (error.InnerException is SqlException { Number: 2601 or 2627 or 547 })
        {
            await transaccion.RollbackAsync();
            db.ChangeTracker.Clear();
            throw new AppException("No se pudo guardar el parto. Compruebe los progenitores y los códigos únicos de las crías.");
        }
    }

    public Task<Parto?> ObtenerAsync(int madreId, int id) =>
        db.Set<Parto>().AsNoTracking().Include(parto => parto.Crias)
            .SingleOrDefaultAsync(parto => parto.Id == id && parto.MadreId == madreId);
}
