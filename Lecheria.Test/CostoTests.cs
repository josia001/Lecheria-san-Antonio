using System;
using System.Linq;
using System.Threading.Tasks;
using Lecheria.Application.DTOs.Finanzas;
using Lecheria.Domain.Entities;
using Lecheria.Infrastructure;
using Lecheria.Infrastructure.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Lecheria.Test;

/// <summary>
/// Pruebas automatizadas de la HU-17.
/// Registrar y consultar costos de producción.
/// </summary>
public class CostoTests
{
    // ==========================================
    // PRUEBA 1: REGISTRAR Y PERSISTIR COSTO
    // ==========================================

    [Fact]
    public async Task RegistrarCostoValido_PersisteEnSqlServer()
    {
        await using var prueba = await BasePrueba.CrearAsync();

        var servicio = new CostoService(prueba.Db);

        var solicitud = new RegistrarCostoDto
        {
            Fecha = new DateTime(2026, 12, 9, 8, 30, 0),
            Concepto = "Compra de alimentos",
            Importe = 5500.1250m
        };

        var resultado = await servicio.RegistrarAsync(solicitud);

        Assert.True(resultado.Id > 0);
        Assert.Equal(solicitud.Fecha.Value, resultado.Fecha);
        Assert.Equal("Compra de alimentos", resultado.Concepto);
        Assert.Equal(5500.1250m, resultado.Importe);

        // Verificar persistencia mediante otro contexto.

        await using var consulta = new LecheriaDb(prueba.Opciones);

        var guardado = await consulta.Set<Costo>()
            .AsNoTracking()
            .SingleAsync();

        Assert.Equal(resultado.Id, guardado.Id);
        Assert.Equal(resultado.Fecha, guardado.Fecha);
        Assert.Equal(resultado.Concepto, guardado.Concepto);
        Assert.Equal(resultado.Importe, guardado.Importe);
    }

    // ==========================================
    // PRUEBA 2: PERMITIR IMPORTE CERO
    // ==========================================

    [Fact]
    public async Task RegistrarCostoConImporteCero_EsValido()
    {
        await using var prueba = await BasePrueba.CrearAsync();

        var servicio = new CostoService(prueba.Db);

        var solicitud = SolicitudValida();
        solicitud.Importe = 0m;

        var resultado = await servicio.RegistrarAsync(solicitud);

        Assert.Equal(0m, resultado.Importe);

        Assert.Equal(
            1,
            await prueba.Db.Set<Costo>().CountAsync());
    }

    // ==========================================
    // PRUEBA 3: RECHAZAR IMPORTE NEGATIVO
    // ==========================================

    [Fact]
    public async Task RegistrarCostoNegativo_NoGuardaRegistro()
    {
        await using var prueba = await BasePrueba.CrearAsync();

        var servicio = new CostoService(prueba.Db);

        var solicitud = SolicitudValida();
        solicitud.Importe = -500m;

        await Assert.ThrowsAsync<ArgumentException>(
            () => servicio.RegistrarAsync(solicitud));

        Assert.Empty(
            await prueba.Db.Set<Costo>().ToListAsync());
    }

    // ==========================================
    // PRUEBA 4: VALIDAR CONCEPTO OBLIGATORIO
    // ==========================================

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task RegistrarCostoSinConcepto_NoGuardaRegistro(
        string concepto)
    {
        await using var prueba = await BasePrueba.CrearAsync();

        var servicio = new CostoService(prueba.Db);

        var solicitud = SolicitudValida();
        solicitud.Concepto = concepto;

        await Assert.ThrowsAsync<ArgumentException>(
            () => servicio.RegistrarAsync(solicitud));

        Assert.Empty(
            await prueba.Db.Set<Costo>().ToListAsync());
    }

    // ==========================================
    // PRUEBA 5: VALIDAR FECHA OBLIGATORIA
    // ==========================================

    [Fact]
    public async Task RegistrarCostoSinFecha_NoGuardaRegistro()
    {
        await using var prueba = await BasePrueba.CrearAsync();

        var servicio = new CostoService(prueba.Db);

        var solicitud = SolicitudValida();
        solicitud.Fecha = null;

        await Assert.ThrowsAsync<ArgumentException>(
            () => servicio.RegistrarAsync(solicitud));

        Assert.Empty(
            await prueba.Db.Set<Costo>().ToListAsync());
    }

    // ==========================================
    // PRUEBA 6: RECHAZAR FECHA PREDETERMINADA
    // ==========================================

    [Fact]
    public async Task RegistrarCostoConFechaInvalida_NoGuardaRegistro()
    {
        await using var prueba = await BasePrueba.CrearAsync();

        var servicio = new CostoService(prueba.Db);

        var solicitud = SolicitudValida();
        solicitud.Fecha = DateTime.MinValue;

        await Assert.ThrowsAsync<ArgumentException>(
            () => servicio.RegistrarAsync(solicitud));

        Assert.Empty(
            await prueba.Db.Set<Costo>().ToListAsync());
    }

    // ==========================================
    // PRUEBA 7: VALIDAR IMPORTE OBLIGATORIO
    // ==========================================

    [Fact]
    public async Task RegistrarCostoSinImporte_NoGuardaRegistro()
    {
        await using var prueba = await BasePrueba.CrearAsync();

        var servicio = new CostoService(prueba.Db);

        var solicitud = SolicitudValida();
        solicitud.Importe = null;

        await Assert.ThrowsAsync<ArgumentException>(
            () => servicio.RegistrarAsync(solicitud));

        Assert.Empty(
            await prueba.Db.Set<Costo>().ToListAsync());
    }

    // ==========================================
    // PRUEBA 8: VALIDAR PRECISION DECIMAL
    // ==========================================

    [Fact]
    public async Task RegistrarCostoConExcesoDeDecimales_EsRechazado()
    {
        await using var prueba = await BasePrueba.CrearAsync();

        var servicio = new CostoService(prueba.Db);

        var solicitud = SolicitudValida();
        solicitud.Importe = 1250.12345m;

        await Assert.ThrowsAsync<ArgumentException>(
            () => servicio.RegistrarAsync(solicitud));

        Assert.Empty(
            await prueba.Db.Set<Costo>().ToListAsync());
    }

    // ==========================================
    // PRUEBA 9: VALIDAR LIMITE MONETARIO
    // ==========================================

    [Fact]
    public async Task RegistrarCostoSuperiorAlLimite_EsRechazado()
    {
        await using var prueba = await BasePrueba.CrearAsync();

        var servicio = new CostoService(prueba.Db);

        var solicitud = SolicitudValida();
        solicitud.Importe = 100000000000000m;

        await Assert.ThrowsAsync<ArgumentException>(
            () => servicio.RegistrarAsync(solicitud));

        Assert.Empty(
            await prueba.Db.Set<Costo>().ToListAsync());
    }

    // ==========================================
    // PRUEBA 10: CONSULTAR TODOS LOS COSTOS
    // ==========================================

    [Fact]
    public async Task ConsultarCostos_DevuelveRegistrosOrdenados()
    {
        await using var prueba = await BasePrueba.CrearAsync();

        var servicio = new CostoService(prueba.Db);

        await servicio.RegistrarAsync(new RegistrarCostoDto
        {
            Fecha = new DateTime(2026, 12, 10),
            Concepto = "Medicamentos",
            Importe = 2000m
        });

        await servicio.RegistrarAsync(new RegistrarCostoDto
        {
            Fecha = new DateTime(2026, 12, 9),
            Concepto = "Alimentos",
            Importe = 3500m
        });

        var resultado = await servicio.ConsultarAsync();

        Assert.Equal(2, resultado.Count);

        Assert.Equal("Alimentos", resultado[0].Concepto);
        Assert.Equal("Medicamentos", resultado[1].Concepto);

        Assert.Equal(
            5500m,
            resultado.Sum(c => c.Importe));
    }

    // ==========================================
    // PRUEBA 11: FILTRAR COSTOS POR PERIODO
    // ==========================================

    [Fact]
    public async Task ConsultarCostosPorPeriodo_RespetaFechasInclusivas()
    {
        await using var prueba = await BasePrueba.CrearAsync();

        var servicio = new CostoService(prueba.Db);

        var fecha = new DateTime(2026, 12, 9);

        await servicio.RegistrarAsync(new RegistrarCostoDto
        {
            Fecha = fecha.AddDays(-1),
            Concepto = "Costo anterior",
            Importe = 100m
        });

        await servicio.RegistrarAsync(new RegistrarCostoDto
        {
            Fecha = fecha,
            Concepto = "Costo inicial",
            Importe = 500m
        });

        await servicio.RegistrarAsync(new RegistrarCostoDto
        {
            Fecha = fecha.AddDays(1).AddTicks(-1),
            Concepto = "Costo final",
            Importe = 800m
        });

        await servicio.RegistrarAsync(new RegistrarCostoDto
        {
            Fecha = fecha.AddDays(1),
            Concepto = "Costo posterior",
            Importe = 200m
        });

        var resultado = await servicio.ConsultarAsync(
            fecha,
            fecha);

        Assert.Equal(2, resultado.Count);

        Assert.Equal(
            1300m,
            resultado.Sum(c => c.Importe));

        Assert.All(resultado, costo =>
            Assert.Equal(fecha.Date, costo.Fecha.Date));
    }

    // ==========================================
    // PRUEBA 12: CONSULTAR PERIODO VACIO
    // ==========================================

    [Fact]
    public async Task ConsultarPeriodoSinCostos_DevuelveListaVacia()
    {
        await using var prueba = await BasePrueba.CrearAsync();

        var servicio = new CostoService(prueba.Db);

        await servicio.RegistrarAsync(SolicitudValida());

        var resultado = await servicio.ConsultarAsync(
            new DateTime(2026, 1, 1),
            new DateTime(2026, 1, 31));

        Assert.Empty(resultado);
    }

    // ==========================================
    // PRUEBA 13: RECHAZAR FECHAS INVERTIDAS
    // ==========================================

    [Fact]
    public async Task ConsultarCostosConFechasInvertidas_EsRechazado()
    {
        await using var prueba = await BasePrueba.CrearAsync();

        var servicio = new CostoService(prueba.Db);

        await Assert.ThrowsAsync<ArgumentException>(
            () => servicio.ConsultarAsync(
                new DateTime(2026, 12, 31),
                new DateTime(2026, 12, 1)));
    }

    // ==========================================
    // PRUEBA 14: NORMALIZAR CONCEPTO
    // ==========================================

    [Fact]
    public async Task RegistrarCosto_EliminaEspaciosDelConcepto()
    {
        await using var prueba = await BasePrueba.CrearAsync();

        var servicio = new CostoService(prueba.Db);

        var solicitud = SolicitudValida();

        solicitud.Concepto = "   Compra de alimentos   ";

        var resultado = await servicio.RegistrarAsync(solicitud);

        Assert.Equal(
            "Compra de alimentos",
            resultado.Concepto);

        var guardado = await prueba.Db.Set<Costo>()
            .SingleAsync();

        Assert.Equal(
            "Compra de alimentos",
            guardado.Concepto);
    }

    // ==========================================
    // SOLICITUD VALIDA PARA LAS PRUEBAS
    // ==========================================

    private static RegistrarCostoDto SolicitudValida() => new()
    {
        Fecha = new DateTime(2026, 12, 9, 8, 30, 0),
        Concepto = "Compra de alimentos",
        Importe = 1500m
    };

    // ==========================================
    // BASE DE DATOS TEMPORAL E INDEPENDIENTE
    // ==========================================

    private sealed class BasePrueba : IAsyncDisposable
    {
        public LecheriaDb Db { get; }

        public DbContextOptions<LecheriaDb> Opciones { get; }

        private BasePrueba(
            LecheriaDb db,
            DbContextOptions<LecheriaDb> opciones)
        {
            Db = db;
            Opciones = opciones;
        }

        public static async Task<BasePrueba> CrearAsync()
        {
            var conexion = Environment.GetEnvironmentVariable(
                "Lecheria__SqlServerPruebas")
                ?? throw new InvalidOperationException(
                    "Configure Lecheria__SqlServerPruebas.");

            var builder = new SqlConnectionStringBuilder(conexion)
            {
                InitialCatalog =
                    $"LecheriaPruebas_{Guid.NewGuid():N}",

                AttachDBFilename = string.Empty
            };

            var opciones =
                new DbContextOptionsBuilder<LecheriaDb>()
                    .UseSqlServer(builder.ConnectionString)
                    .Options;

            var db = new LecheriaDb(opciones);

            try
            {
                await db.Database.MigrateAsync();

                return new BasePrueba(db, opciones);
            }
            catch
            {
                try
                {
                    await db.Database.EnsureDeletedAsync();
                }
                finally
                {
                    await db.DisposeAsync();
                }

                throw;
            }
        }

        public async ValueTask DisposeAsync()
        {
            try
            {
                await Db.Database.EnsureDeletedAsync();
            }
            finally
            {
                await Db.DisposeAsync();
            }
        }
    }
}