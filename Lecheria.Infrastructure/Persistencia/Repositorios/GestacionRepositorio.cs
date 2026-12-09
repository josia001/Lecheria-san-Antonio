using Lecheria.Application.Exception;
using Lecheria.Application.Interfaces;
using Lecheria.Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Lecheria.Infrastructure;

public class GestacionRepositorio(LecheriaDb db) : IGestacionRepository
{
    private IQueryable<Gestacion> Fichas => db.Set<Gestacion>()
        .Include(g => g.Controles).Include(g => g.Crias).ThenInclude(c => c.Res)
        .AsSingleQuery();

    public Task<Gestacion?> ObtenerAsync(int id) => Fichas.SingleOrDefaultAsync(g => g.Id == id);
    public Task<List<Gestacion>> HistorialAsync(int madreId) => Fichas.AsNoTracking()
        .Where(g => g.MadreId == madreId).OrderByDescending(g => g.Inicio).ToListAsync();
    public void Agregar(Gestacion gestacion) => db.Add(gestacion);

    public async Task GuardarAsync()
    {
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException)
        {
            throw new AppException("Otro usuario modificó la gestación. Consulte su ficha antes de continuar.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw new AppException("Ya existe una gestación abierta para la madre o un código de cría duplicado.");
        }
    }
}
