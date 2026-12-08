using Lecheria.Application.Dtos;
using Lecheria.Application.Exception;
using Lecheria.Application.Interfaces;
using Lecheria.Domain.Entities;
using Lecheria.Domain.Enums;

namespace Lecheria.Application.Service;

public class PartoService(IResRepository reses, IPartoRepository partos)
{
    public async Task<Parto> RegistrarAsync(int madreId, RegistrarPartoRequest solicitud)
    {
        if (solicitud.Fecha == default || solicitud.Fecha > DateOnly.FromDateTime(DateTime.Today))
            throw new AppException("Indique una fecha de parto válida.");
        if (solicitud.Crias is null || solicitud.Crias.Count == 0)
            throw new AppException("Indique al menos una cría.");

        var madre = await reses.GetByIdAsync(madreId)
            ?? throw new NoEncontradoException("La madre no está registrada.");
        if (madre.Sexo != Sexo.Hembra || madre.FechaNacimiento >= solicitud.Fecha)
            throw new AppException("La madre debe ser una hembra nacida antes del parto.");

        if (solicitud.PadreId is int padreId)
        {
            var padre = await reses.GetByIdAsync(padreId)
                ?? throw new NoEncontradoException("El padre indicado no está registrado.");
            if (padre.Sexo != Sexo.Macho || padre.FechaNacimiento >= solicitud.Fecha)
                throw new AppException("El padre debe ser un macho nacido antes del parto.");
        }

        var parto = new Parto { MadreId = madreId, PadreId = solicitud.PadreId, Fecha = solicitud.Fecha };
        var codigos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var cria in solicitud.Crias)
        {
            if (cria is null)
                throw new AppException("Los datos de cada cría son obligatorios.");
            ResService.Validar(cria.Codigo, cria.Raza, solicitud.Fecha, cria.Peso, cria.Sexo, EstadoRes.Activa);
            var codigo = cria.Codigo.Trim();
            if (!codigos.Add(codigo) || await reses.GetByCodigoAsync(codigo) is not null)
                throw new AppException($"El código '{codigo}' ya existe o se repite en el parto.");

            parto.Crias.Add(new Res
            {
                Codigo = codigo,
                Raza = cria.Raza.Trim(),
                Sexo = cria.Sexo,
                FechaNacimiento = solicitud.Fecha,
                Peso = cria.Peso,
                Estado = EstadoRes.Activa,
                MadreId = madreId,
                PadreId = solicitud.PadreId
            });
        }

        await partos.RegistrarAsync(parto);
        return parto;
    }

    public async Task<Parto> ObtenerAsync(int madreId, int id) =>
        await partos.ObtenerAsync(madreId, id)
        ?? throw new NoEncontradoException("Parto no encontrado para esta madre.");
}
