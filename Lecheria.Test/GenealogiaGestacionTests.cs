using Lecheria.Application.Dtos;
using Lecheria.Application.Service;
using Lecheria.Domain.Entities;
using Lecheria.Domain.Enums;
using Lecheria.Infrastructure;
using Lecheria.Infrastructure.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Lecheria.Test;

public class GenealogiaGestacionTests
{
    [Fact]
    public async Task Genealogia_recupera_filiacion_anterior_sin_duplicar_ni_sobrescribir_relaciones()
    {
        await using var prueba = await BasePrueba.CrearAsync();
        var madre = NuevaRes("MADRE-ANTERIOR");
        var otraMadre = NuevaRes("OTRA-MADRE");
        prueba.Db.AddRange(madre, otraMadre);
        await prueba.Db.SaveChangesAsync();

        var anterior = NuevaRes("CRIA-ANTERIOR");
        var directa = NuevaRes("CRIA-DIRECTA");
        directa.MadreId = madre.Id;
        var filiacionActual = NuevaRes("CRIA-FILIACION-ACTUAL");
        filiacionActual.MadreId = otraMadre.Id;
        var fecha = new DateOnly(2026, 11, 30);
        foreach (var cria in new[] { anterior, directa, filiacionActual })
            cria.FechaNacimiento = fecha;
        prueba.Db.AddRange(anterior, directa, filiacionActual);
        await prueba.Db.SaveChangesAsync();
        prueba.Db.Add(new Gestacion
        {
            MadreId = madre.Id,
            Inicio = new DateOnly(2026, 1, 1),
            FechaProbableParto = fecha,
            FechaParto = fecha,
            Crias = new List<CriaParto>
            {
                new() { Res = anterior, PesoNacimiento = 35 },
                new() { Res = directa, PesoNacimiento = 35 },
                new() { Res = filiacionActual, PesoNacimiento = 35 }
            }
        });
        await prueba.Db.SaveChangesAsync();

        await using var consulta = new LecheriaDb(prueba.Opciones);
        var genealogia = new GenealogiaService(consulta);
        Assert.Equal(madre.Id, (await genealogia.ObtenerAsync(anterior.Id)).Madre?.Id);
        Assert.Equal(otraMadre.Id, (await genealogia.ObtenerAsync(filiacionActual.Id)).Madre?.Id);
        var descendientes = (await genealogia.ObtenerAsync(madre.Id)).Descendientes;
        Assert.Equal(2, descendientes.Count);
        Assert.Contains(descendientes, cria => cria.Id == anterior.Id);
        Assert.Contains(descendientes, cria => cria.Id == directa.Id);
        Assert.Single((await genealogia.ObtenerAsync(otraMadre.Id)).Descendientes);
        Assert.Null((await consulta.Set<Res>().AsNoTracking().SingleAsync(res => res.Id == anterior.Id)).MadreId);
    }

    [Fact]
    public async Task Parto_de_gestacion_guarda_la_madre_de_la_cria_y_se_refleja_en_genealogia()
    {
        await using var prueba = await BasePrueba.CrearAsync();
        var madre = NuevaRes("MADRE-GESTACION");
        prueba.Db.Add(madre);
        await prueba.Db.SaveChangesAsync();
        var servicio = new GestacionService(new GestacionRepositorio(prueba.Db), new ResRepositorio(prueba.Db));
        var gestacion = await servicio.IniciarAsync(new IniciarGestacion(
            madre.Id, new DateOnly(2026, 1, 1), new DateOnly(2026, 10, 10)));
        var parto = await servicio.PartoAsync(gestacion.Id, new RegistrarParto(
            new DateOnly(2026, 12, 1), null,
            new List<DatosCria> { new("CRIA-GESTACION", "Holstein", Sexo.Hembra, 35) }));
        var cria = Assert.Single(parto.Crias);

        await using var consulta = new LecheriaDb(prueba.Opciones);
        Assert.Equal(madre.Id, (await consulta.Set<Res>().SingleAsync(res => res.Id == cria.ResId)).MadreId);
        var genealogia = new GenealogiaService(consulta);
        Assert.Equal(madre.Id, (await genealogia.ObtenerAsync(cria.ResId)).Madre?.Id);
        Assert.Equal(cria.ResId, Assert.Single((await genealogia.ObtenerAsync(madre.Id)).Descendientes).Id);
    }

    private static Res NuevaRes(string codigo) => new()
    {
        Codigo = codigo,
        Raza = "Holstein",
        Sexo = Sexo.Hembra,
        FechaNacimiento = new DateOnly(2019, 1, 1),
        Peso = 450,
        Estado = EstadoRes.Activa
    };

    private sealed class BasePrueba(LecheriaDb db, DbContextOptions<LecheriaDb> opciones) : IAsyncDisposable
    {
        public LecheriaDb Db => db;
        public DbContextOptions<LecheriaDb> Opciones => opciones;

        public static async Task<BasePrueba> CrearAsync()
        {
            var conexion = Environment.GetEnvironmentVariable("Lecheria__SqlServerPruebas")
                ?? throw new InvalidOperationException("Configure Lecheria__SqlServerPruebas antes de ejecutar estas pruebas.");
            var builder = new SqlConnectionStringBuilder(conexion)
            {
                InitialCatalog = $"LecheriaPruebas_{Guid.NewGuid():N}",
                AttachDBFilename = string.Empty
            };
            var opciones = new DbContextOptionsBuilder<LecheriaDb>().UseSqlServer(builder.ConnectionString).Options;
            var db = new LecheriaDb(opciones);
            try
            {
                await db.Database.EnsureCreatedAsync();
                return new BasePrueba(db, opciones);
            }
            catch
            {
                try { await db.Database.EnsureDeletedAsync(); }
                finally { await db.DisposeAsync(); }
                throw;
            }
        }

        public async ValueTask DisposeAsync()
        {
            try { await db.Database.EnsureDeletedAsync(); }
            finally { await db.DisposeAsync(); }
        }
    }
}
