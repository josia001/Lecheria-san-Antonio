using Lecheria.Application.Dtos;
using Lecheria.Application.Exception;
using Lecheria.Application.Service;
using Lecheria.Domain.Entities;
using Lecheria.Domain.Enums;
using Lecheria.Infrastructure;
using Lecheria.Infrastructure.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Lecheria.Test;

public class PartosGenealogiaFinanzasTests
{
    [Fact]
    public async Task Parto_multiple_persiste_fichas_y_genealogia_de_los_dos_progenitores()
    {
        await using var prueba = await BasePrueba.CrearAsync();
        var madre = NuevaRes("MADRE-001", Sexo.Hembra);
        var padre = NuevaRes("PADRE-001", Sexo.Macho);
        prueba.Db.AddRange(madre, padre);
        await prueba.Db.SaveChangesAsync();

        var solicitud = SolicitudValida(" CRIA-001 ", "CRIA-002");
        solicitud.PadreId = padre.Id;
        var parto = await ServicioPartos(prueba.Db).RegistrarAsync(madre.Id, solicitud);

        await using var consulta = new LecheriaDb(prueba.Opciones);
        var guardado = await new PartoRepositorio(consulta).ObtenerAsync(madre.Id, parto.Id);
        Assert.NotNull(guardado);
        Assert.Equal(2, guardado.Crias.Count);
        Assert.All(guardado.Crias, cria =>
        {
            Assert.Equal(madre.Id, cria.MadreId);
            Assert.Equal(padre.Id, cria.PadreId);
            Assert.Equal(parto.Id, cria.PartoId);
            Assert.Equal(solicitud.Fecha, cria.FechaNacimiento);
        });

        var genealogia = new GenealogiaService(consulta);
        var criaRegistrada = guardado.Crias.Single(cria => cria.Codigo == "CRIA-001");
        var ficha = await genealogia.ObtenerAsync(criaRegistrada.Id);
        Assert.Equal(madre.Id, ficha.Madre?.Id);
        Assert.Equal(padre.Id, ficha.Padre?.Id);
        Assert.Equal(2, (await genealogia.ObtenerAsync(madre.Id)).Descendientes.Count);
        Assert.Equal(2, (await genealogia.ObtenerAsync(padre.Id)).Descendientes.Count);
        await Assert.ThrowsAsync<NoEncontradoException>(() => genealogia.ObtenerAsync(int.MaxValue));
    }

    [Fact]
    public async Task Datos_invalidos_no_crean_partos_ni_crias_y_el_padre_puede_desconocerse()
    {
        await using var prueba = await BasePrueba.CrearAsync();
        var madre = NuevaRes("MADRE-001", Sexo.Hembra);
        prueba.Db.Add(madre);
        await prueba.Db.SaveChangesAsync();
        var servicio = ServicioPartos(prueba.Db);
        var sinRelaciones = await new GenealogiaService(prueba.Db).ObtenerAsync(madre.Id);
        Assert.Null(sinRelaciones.Madre);
        Assert.Null(sinRelaciones.Padre);
        Assert.Empty(sinRelaciones.Descendientes);
        Assert.Contains("Sin descendencia registrada.", sinRelaciones.Avisos);
        var pesoInvalido = SolicitudValida("CRIA-001", "CRIA-002");
        pesoInvalido.Crias[1]!.Peso = 0;
        var solicitudes = new[]
        {
            SolicitudValida("madre-001"),
            SolicitudValida("CRIA-DUP", " cria-dup "),
            pesoInvalido
        };

        foreach (var solicitud in solicitudes)
        {
            await Assert.ThrowsAsync<AppException>(() => servicio.RegistrarAsync(madre.Id, solicitud));
            Assert.Equal(1, await prueba.Db.Set<Res>().CountAsync());
            Assert.Equal(0, await prueba.Db.Set<Parto>().CountAsync());
        }
        await Assert.ThrowsAsync<NoEncontradoException>(() =>
            servicio.RegistrarAsync(int.MaxValue, SolicitudValida("CRIA-001")));

        var parto = await servicio.RegistrarAsync(madre.Id, SolicitudValida("CRIA-001"));
        Assert.Null(parto.PadreId);
        var cria = Assert.Single(parto.Crias);
        Assert.Null(cria.PadreId);
        Assert.Equal(madre.Id, cria.MadreId);

        await using var consulta = new LecheriaDb(prueba.Opciones);
        var ficha = await new GenealogiaService(consulta).ObtenerAsync(cria.Id);
        Assert.NotNull(ficha.Madre);
        Assert.Null(ficha.Padre);
        Assert.Contains("Padre no registrado.", ficha.Avisos);
        Assert.Equal(2, await consulta.Set<Res>().CountAsync());
        Assert.Equal(1, await consulta.Set<Parto>().CountAsync());
    }

    [Fact]
    public async Task Error_de_unicidad_en_sql_revierte_el_parto_y_todas_sus_crias()
    {
        await using var prueba = await BasePrueba.CrearAsync();
        var madre = NuevaRes("MADRE-001", Sexo.Hembra);
        prueba.Db.AddRange(madre, NuevaRes("CODIGO-EXISTENTE", Sexo.Macho));
        await prueba.Db.SaveChangesAsync();
        var parto = new Parto
        {
            MadreId = madre.Id,
            Fecha = new DateOnly(2026, 12, 1),
            Crias = new List<Res>
            {
                NuevaRes("CRIA-NUEVA", Sexo.Hembra),
                NuevaRes("CODIGO-EXISTENTE", Sexo.Macho)
            }
        };
        foreach (var cria in parto.Crias)
        {
            cria.MadreId = madre.Id;
            cria.FechaNacimiento = parto.Fecha;
        }

        await Assert.ThrowsAsync<AppException>(() => new PartoRepositorio(prueba.Db).RegistrarAsync(parto));

        await using var consulta = new LecheriaDb(prueba.Opciones);
        Assert.Equal(2, await consulta.Set<Res>().CountAsync());
        Assert.Equal(0, await consulta.Set<Parto>().CountAsync());
        Assert.False(await consulta.Set<Res>().AnyAsync(res => res.Codigo == "CRIA-NUEVA"));
    }

    [Fact]
    public async Task Resumen_respeta_fechas_inclusivas_importes_decimales_y_periodos_sin_movimientos()
    {
        await using var prueba = await BasePrueba.CrearAsync();
        var fecha = new DateTime(2026, 12, 1);
        prueba.Db.AddRange(
            new Venta { Fecha = fecha, Producto = "Leche", Cantidad = 10, Importe = 100.125m },
            new Venta { Fecha = fecha.AddDays(1).AddTicks(-1), Producto = "Leche", Cantidad = 20, Importe = 200.5m },
            new Venta { Fecha = fecha.AddDays(1), Producto = "Leche", Cantidad = 1, Importe = 999m },
            new Costo { Fecha = fecha.AddHours(12), Concepto = "Alimento", Importe = 80.125m },
            new Costo { Fecha = fecha.AddDays(-1), Concepto = "Fuera de período", Importe = 999m });
        await prueba.Db.SaveChangesAsync();

        var servicio = new ResumenFinancieroService(prueba.Db);
        var dia = DateOnly.FromDateTime(fecha);
        var resumen = await servicio.ConsultarAsync(dia, dia);
        Assert.Equal(300.625m, resumen.TotalVentas);
        Assert.Equal(80.125m, resumen.TotalCostos);
        Assert.Equal(220.5m, resumen.Resultado);
        Assert.Equal(2, resumen.CantidadVentas);
        Assert.Equal(1, resumen.CantidadCostos);
        Assert.True(resumen.HayMovimientos);

        var vacio = await servicio.ConsultarAsync(dia.AddDays(10), dia.AddDays(11));
        Assert.Equal(0m, vacio.TotalVentas);
        Assert.Equal(0m, vacio.TotalCostos);
        Assert.Equal(0m, vacio.Resultado);
        Assert.False(vacio.HayMovimientos);
        Assert.False(string.IsNullOrWhiteSpace(vacio.Mensaje));
        Assert.False((await servicio.ConsultarAsync(DateOnly.MaxValue, DateOnly.MaxValue)).HayMovimientos);
        await Assert.ThrowsAsync<AppException>(() => servicio.ConsultarAsync(dia.AddDays(1), dia));
        await Assert.ThrowsAsync<AppException>(() => servicio.ConsultarAsync(default, dia));
        await Assert.ThrowsAsync<AppException>(() => servicio.ConsultarAsync(dia, default));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Ampliar_esquema_anterior_conserva_la_res_y_permite_registrar_partos(bool inicializacionHeredada)
    {
        await using var prueba = await BasePrueba.CrearAsync("20261118185755_RegistroAlimentacion");
        var codigo = "MADRE-ANTERIOR";
        var raza = "Holstein";
        var fechaNacimiento = new DateTime(2019, 1, 1);
        var sexo = (int)Sexo.Hembra;
        var estado = (int)EstadoRes.Activa;
        var peso = 450m;
        await prueba.Db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO dbo.Res (Codigo, Raza, Sexo, FechaNacimiento, Peso, Estado)
            VALUES ({codigo}, {raza}, {sexo}, {fechaNacimiento}, {peso}, {estado});
            """);

        if (inicializacionHeredada)
        {
            await prueba.Db.InicializarAsync();
            await prueba.Db.InicializarAsync();
        }
        else
        {
            await prueba.Db.Database.MigrateAsync();
            await prueba.Db.Database.MigrateAsync();
            Assert.Empty(await prueba.Db.Database.GetPendingMigrationsAsync());
            Assert.False(prueba.Db.Database.HasPendingModelChanges());
        }

        var madre = await prueba.Db.Set<Res>().SingleAsync();
        Assert.Equal(codigo, madre.Codigo);
        Assert.Equal(peso, madre.Peso);
        Assert.Null(madre.MadreId);
        Assert.Null(madre.PadreId);
        Assert.Null(madre.PartoId);
        var parto = await ServicioPartos(prueba.Db).RegistrarAsync(madre.Id, SolicitudValida("CRIA-AMPLIADA"));
        Assert.Single(parto.Crias);
        Assert.Equal(2, await prueba.Db.Set<Res>().CountAsync());
        Assert.Equal(1, await prueba.Db.Set<Parto>().CountAsync());
        var resumen = await new ResumenFinancieroService(prueba.Db)
            .ConsultarAsync(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 1));
        Assert.False(resumen.HayMovimientos);
    }

    private static PartoService ServicioPartos(LecheriaDb db) =>
        new(new ResRepositorio(db), new PartoRepositorio(db));

    private static Res NuevaRes(string codigo, Sexo sexo) => new()
    {
        Codigo = codigo,
        Raza = "Holstein",
        Sexo = sexo,
        FechaNacimiento = new DateOnly(2019, 1, 1),
        Peso = 450,
        Estado = EstadoRes.Activa
    };

    private static RegistrarPartoRequest SolicitudValida(params string[] codigos) => new()
    {
        Fecha = new DateOnly(2026, 12, 1),
        Crias = codigos.Select(codigo => (RegistrarCriaRequest?)new RegistrarCriaRequest
        {
            Codigo = codigo,
            Raza = "Holstein",
            Sexo = Sexo.Hembra,
            Peso = 35
        }).ToList()
    };

    private sealed class BasePrueba(LecheriaDb db, DbContextOptions<LecheriaDb> opciones) : IAsyncDisposable
    {
        public LecheriaDb Db => db;
        public DbContextOptions<LecheriaDb> Opciones => opciones;

        public static async Task<BasePrueba> CrearAsync(string? migracionInicial = null)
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
                if (migracionInicial is null)
                    await db.Database.EnsureCreatedAsync();
                else
                    await db.GetService<IMigrator>().MigrateAsync(migracionInicial);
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
