using Lecheria.Application.Dtos;
using Lecheria.Application.Exception;
using Lecheria.Application.Interfaces;
using Lecheria.Domain.Entities;
using Lecheria.Domain.Enums;

namespace Lecheria.Application.Service;

public class GestacionService(IGestacionRepository gestaciones, IResRepository reses)
{
    private static DateOnly Hoy => DateOnly.FromDateTime(DateTime.Today);

    public async Task<FichaGestacion> IniciarAsync(IniciarGestacion datos)
    {
        var madre = await reses.GetByIdAsync(datos.MadreId)
            ?? throw new NoEncontradoException("Madre no encontrada.");
        if (madre.Sexo != Sexo.Hembra || madre.Estado is EstadoRes.Baja or EstadoRes.Vendida)
            throw new AppException("Seleccione una hembra que pertenezca al hato.");
        if (datos.Inicio <= madre.FechaNacimiento || datos.Inicio > Hoy || datos.FechaProbableParto <= datos.Inicio)
            throw new AppException("Revise las fechas de inicio y de parto probable.");

        var historial = await gestaciones.HistorialAsync(madre.Id);
        if (historial.Any(g => !g.FechaParto.HasValue || g.FechaParto >= datos.Inicio))
            throw new AppException("La nueva gestación debe comenzar después del último parto y sin otra gestación abierta.");

        var gestacion = new Gestacion { MadreId = madre.Id, Inicio = datos.Inicio, FechaProbableParto = datos.FechaProbableParto };
        gestaciones.Agregar(gestacion);
        await gestaciones.GuardarAsync();
        return Ficha(gestacion);
    }

    public async Task<FichaGestacion> ObtenerAsync(int id) => Ficha(await BuscarAsync(id));

    public async Task<List<FichaGestacion>> HistorialAsync(int madreId)
    {
        if (await reses.GetByIdAsync(madreId) is null)
            throw new NoEncontradoException("Res no encontrada.");
        return (await gestaciones.HistorialAsync(madreId)).Select(Ficha).ToList();
    }

    public async Task<FichaGestacion> ControlAsync(int id, RegistrarControl datos)
    {
        var g = await AbiertaAsync(id, datos.Fecha);
        if (string.IsNullOrWhiteSpace(datos.Observacion))
            throw new AppException("Escriba la observación del control.");
        g.Controles.Add(new ControlGestacion { Fecha = datos.Fecha, Observacion = datos.Observacion.Trim() });
        g.Revision++;
        await gestaciones.GuardarAsync();
        return Ficha(g);
    }

    public async Task<FichaGestacion> PartoAsync(int id, RegistrarParto datos)
    {
        var g = await AbiertaAsync(id, datos.Fecha);
        if (g.Controles.Any(c => c.Fecha > datos.Fecha))
            throw new AppException("El parto debe ser posterior o igual al último control.");
        if (datos.Crias is null || datos.Crias.Count == 0)
            throw new AppException("Registre al menos una cría.");

        var crias = new List<CriaParto>();
        var codigos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var cria in datos.Crias)
        {
            if (cria is null)
                throw new AppException("Complete los datos de cada cría.");
            ResService.Validar(cria.Codigo, cria.Raza, datos.Fecha, cria.Peso, cria.Sexo, EstadoRes.Activa);
            var codigo = cria.Codigo.Trim();
            if (!codigos.Add(codigo) || await reses.GetByCodigoAsync(codigo) is not null)
                throw new AppException($"El código '{codigo}' ya está en uso.");
            crias.Add(new CriaParto { PesoNacimiento = cria.Peso, Res = new Res { Codigo = codigo, Raza = cria.Raza.Trim(),
                Sexo = cria.Sexo, Peso = cria.Peso, FechaNacimiento = datos.Fecha, MadreId = g.MadreId } });
        }
        g.Crias.AddRange(crias);
        g.FechaParto = datos.Fecha;
        g.ObservacionesParto = datos.Observaciones?.Trim();
        g.Revision++;
        await gestaciones.GuardarAsync();
        return Ficha(g);
    }

    private async Task<Gestacion> BuscarAsync(int id) => await gestaciones.ObtenerAsync(id)
        ?? throw new NoEncontradoException("Gestación no encontrada.");

    private async Task<Gestacion> AbiertaAsync(int id, DateOnly fecha)
    {
        var g = await BuscarAsync(id);
        if (g.FechaParto.HasValue)
            throw new AppException("Esta gestación ya finalizó.");
        if (fecha < g.Inicio || fecha > Hoy)
            throw new AppException("La fecha debe estar entre el inicio de la gestación y hoy.");
        return g;
    }

    private static FichaGestacion Ficha(Gestacion g) => new(g.Id, g.MadreId, g.Inicio, g.FechaProbableParto,
        g.FechaParto.HasValue ? "Finalizada" : "En curso", g.FechaParto, g.ObservacionesParto,
        g.Controles.OrderBy(c => c.Fecha).ThenBy(c => c.Id).Select(c => new RegistrarControl(c.Fecha, c.Observacion)).ToList(),
        g.Crias.OrderBy(c => c.ResId).Select(c => new FichaCria(c.ResId, c.Res.Codigo, c.Res.Raza, c.Res.Sexo, c.PesoNacimiento)).ToList());
}
