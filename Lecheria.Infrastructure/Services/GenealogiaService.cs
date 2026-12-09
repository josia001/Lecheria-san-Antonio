using Lecheria.Application.Dtos;
using Lecheria.Application.Exception;
using Lecheria.Application.Interfaces;
using Lecheria.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lecheria.Infrastructure.Services;

public class GenealogiaService(LecheriaDb db) : IGenealogiaService
{
    public async Task<GenealogiaResResponse> ObtenerAsync(int id)
    {
        var res = await db.Set<Res>().AsNoTracking().SingleOrDefaultAsync(res => res.Id == id)
            ?? throw new NoEncontradoException("Res no encontrada.");

        var filiacionesAnteriores =
            from cria in db.Set<CriaParto>()
            join gestacion in db.Set<Gestacion>() on cria.GestacionId equals gestacion.Id
            select new { cria.ResId, gestacion.MadreId };

        var madreId = res.MadreId;
        if (madreId is null)
            madreId = await filiacionesAnteriores.Where(filiacion => filiacion.ResId == id)
                .Select(filiacion => (int?)filiacion.MadreId).SingleOrDefaultAsync();

        var progenitores = await db.Set<Res>().AsNoTracking()
            .Where(progenitor => progenitor.Id == madreId || progenitor.Id == res.PadreId)
            .Select(progenitor => new ResGenealogicaResponse(
                progenitor.Id, progenitor.Codigo, progenitor.Sexo, progenitor.FechaNacimiento))
            .ToListAsync();

        var madre = progenitores.SingleOrDefault(progenitor => progenitor.Id == madreId);
        var padre = progenitores.SingleOrDefault(progenitor => progenitor.Id == res.PadreId);
        var criasAnteriores = filiacionesAnteriores.Where(filiacion => filiacion.MadreId == id)
            .Select(filiacion => filiacion.ResId);
        var descendientes = await db.Set<Res>().AsNoTracking()
            .Where(cria => cria.MadreId == id || cria.PadreId == id ||
                (cria.MadreId == null && criasAnteriores.Contains(cria.Id)))
            .OrderBy(cria => cria.FechaNacimiento)
            .ThenBy(cria => cria.Id)
            .Select(cria => new ResGenealogicaResponse(
                cria.Id, cria.Codigo, cria.Sexo, cria.FechaNacimiento))
            .ToListAsync();

        var avisos = new List<string>();
        if (madre is null)
            avisos.Add("Madre no registrada.");
        if (padre is null)
            avisos.Add("Padre no registrado.");
        if (descendientes.Count == 0)
            avisos.Add("Sin descendencia registrada.");

        return new GenealogiaResResponse(
            new ResGenealogicaResponse(res.Id, res.Codigo, res.Sexo, res.FechaNacimiento),
            madre, padre, descendientes, avisos);
    }
}
