using System;
using System.Linq;
using System.Threading.Tasks;
using Lecheria.Application.Exception;
using Lecheria.Domain.Entities;
using Lecheria.Domain.Enums;
using Lecheria.Infrastructure;
using Lecheria.Infrastructure.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Lecheria.Test;

/// <summary>
/// Pruebas automatizadas de la HU-20.
/// Reportes de producción de leche y ventas por período.
/// </summary>
public class ReporteProduccionVentasTests
{
    private static readonly DateOnly Inicio =
        new(2026, 12, 1);

    private static readonly DateOnly Fin =
        new(2026, 12, 31);

    // ==========================================
    // PRUEBA 1: CONSULTAR PERIODO VALIDO
    // ==========================================

    [Fact]
    public async Task ConsultarPeriodoValido_DevuelveReporte()
    {
        await using var prueba = await BasePrueba.CrearAsync();

        var servicio =
            new ReporteProduccionVentasService(prueba.Db);

        var reporte = await servicio.ConsultarAsync(
            Inicio, Fin);

        Assert.NotNull(reporte);
        Assert.Equal(Inicio, reporte.FechaInicio);
        Assert.Equal(Fin, reporte.FechaFin);
    }

    // ==========================================
    // PRUEBA 2: CALCULAR TOTAL DE LITROS
    // ==========================================

    [Fact]
    public async Task ConsultarProduccion_CalculaTotalLitros()
    {
        await using var prueba = await BasePrueba.CrearAsync();

        var res = await CrearResAsync(prueba.Db);

        prueba.Db.AddRange(
            NuevoOrdeno(res.Id,
                new DateTime(2026, 12, 4, 8, 0, 0), 15.5m),

            NuevoOrdeno(res.Id,
                new DateTime(2026, 12, 4, 16, 0, 0), 20.25m),

            NuevoOrdeno(res.Id,
                new DateTime(2026, 12, 5, 8, 0, 0), 10m));

        await prueba.Db.SaveChangesAsync();

        var servicio =
            new ReporteProduccionVentasService(prueba.Db);

        var reporte = await servicio.ConsultarAsync(
            Inicio, Fin);

        Assert.Equal(45.75m, reporte.TotalLitros);
        Assert.Equal(3, reporte.TotalJornadas);
    }

    // ==========================================
    // PRUEBA 3: CALCULAR IMPORTE TOTAL DE VENTAS
    // ==========================================

    [Fact]
    public async Task ConsultarVentas_CalculaImporteTotal()
    {
        await using var prueba = await BasePrueba.CrearAsync();

        prueba.Db.AddRange(
            NuevaVenta(new DateTime(2026, 12, 4), 1500.1250m),
            NuevaVenta(new DateTime(2026, 12, 5), 2500.2500m),
            NuevaVenta(new DateTime(2026, 12, 6), 1000m));

        await prueba.Db.SaveChangesAsync();

        var servicio =
            new ReporteProduccionVentasService(prueba.Db);

        var reporte = await servicio.ConsultarAsync(
            Inicio, Fin);

        Assert.Equal(5000.3750m, reporte.TotalVentas);
    }

    // ==========================================
    // PRUEBA 4: CALCULAR CANTIDAD DE VENTAS
    // ==========================================

    [Fact]
    public async Task ConsultarVentas_CalculaCantidadVentas()
    {
        await using var prueba = await BasePrueba.CrearAsync();

        prueba.Db.AddRange(
            NuevaVenta(new DateTime(2026, 12, 4), 500m),
            NuevaVenta(new DateTime(2026, 12, 4), 700m),
            NuevaVenta(new DateTime(2026, 12, 5), 800m));

        await prueba.Db.SaveChangesAsync();

        var servicio =
            new ReporteProduccionVentasService(prueba.Db);

        var reporte = await servicio.ConsultarAsync(
            Inicio, Fin);

        Assert.Equal(3, reporte.CantidadVentas);
        Assert.Equal(2000m, reporte.TotalVentas);
    }

    // ==========================================
    // PRUEBA 5: AGRUPAR PRODUCCION Y VENTAS
    // ==========================================

    [Fact]
    public async Task ConsultarReporte_AgrupaMovimientosPorDia()
    {
        await using var prueba = await BasePrueba.CrearAsync();

        var res = await CrearResAsync(prueba.Db);

        var fecha = new DateTime(2026, 12, 4);

        prueba.Db.AddRange(
            NuevoOrdeno(res.Id, fecha.AddHours(8), 15m),
            NuevoOrdeno(res.Id, fecha.AddHours(16), 10m),
            NuevaVenta(fecha.AddHours(10), 1000m),
            NuevaVenta(fecha.AddHours(14), 1500m));

        await prueba.Db.SaveChangesAsync();

        var servicio =
            new ReporteProduccionVentasService(prueba.Db);

        var reporte = await servicio.ConsultarAsync(
            Inicio, Fin);

        var detalle = Assert.Single(reporte.Detalle);

        Assert.Equal(new DateOnly(2026, 12, 4), detalle.Fecha);
        Assert.Equal(25m, detalle.LitrosProducidos);
        Assert.Equal(2, detalle.CantidadJornadas);
        Assert.Equal(2500m, detalle.ImporteVentas);
        Assert.Equal(2, detalle.CantidadVentas);
    }

    // ==========================================
    // PRUEBA 6: ORDEN CRONOLOGICO
    // ==========================================

    [Fact]
    public async Task ConsultarReporte_OrdenaFechasAscendentemente()
    {
        await using var prueba = await BasePrueba.CrearAsync();

        var res = await CrearResAsync(prueba.Db);

        prueba.Db.AddRange(
            NuevaVenta(new DateTime(2026, 12, 10), 500m),

            NuevoOrdeno(res.Id,
                new DateTime(2026, 12, 2), 15m),

            NuevaVenta(new DateTime(2026, 12, 5), 700m));

        await prueba.Db.SaveChangesAsync();

        var servicio =
            new ReporteProduccionVentasService(prueba.Db);

        var reporte = await servicio.ConsultarAsync(
            Inicio, Fin);

        var fechasEsperadas = new[]
        {
            new DateOnly(2026, 12, 2),
            new DateOnly(2026, 12, 5),
            new DateOnly(2026, 12, 10)
        };

        Assert.Equal(
            fechasEsperadas,
            reporte.Detalle.Select(d => d.Fecha).ToArray());

        Assert.Equal(3, reporte.Detalle.Count);

        // Una fecha puede contener solamente producción.
        Assert.Equal(15m, reporte.Detalle[0].LitrosProducidos);
        Assert.Equal(0m, reporte.Detalle[0].ImporteVentas);

        // Otra fecha puede contener solamente ventas.
        Assert.Equal(0m, reporte.Detalle[1].LitrosProducidos);
        Assert.Equal(700m, reporte.Detalle[1].ImporteVentas);
    }

    // ==========================================
    // PRUEBA 7: EXCLUIR REGISTROS FUERA DEL PERIODO
    // ==========================================

    [Fact]
    public async Task ConsultarReporte_ExcluyeRegistrosFueraDelPeriodo()
    {
        await using var prueba = await BasePrueba.CrearAsync();

        var res = await CrearResAsync(prueba.Db);

        prueba.Db.AddRange(
            NuevoOrdeno(res.Id,
                new DateTime(2026, 11, 30), 100m),

            NuevoOrdeno(res.Id,
                new DateTime(2026, 12, 4), 25m),

            NuevoOrdeno(res.Id,
                new DateTime(2027, 1, 1), 200m),

            NuevaVenta(new DateTime(2026, 11, 30), 5000m),
            NuevaVenta(new DateTime(2026, 12, 4), 1500m),
            NuevaVenta(new DateTime(2027, 1, 1), 8000m));

        await prueba.Db.SaveChangesAsync();

        var servicio =
            new ReporteProduccionVentasService(prueba.Db);

        var reporte = await servicio.ConsultarAsync(
            Inicio, Fin);

        Assert.Equal(25m, reporte.TotalLitros);
        Assert.Equal(1, reporte.TotalJornadas);
        Assert.Equal(1500m, reporte.TotalVentas);
        Assert.Equal(1, reporte.CantidadVentas);
        Assert.Single(reporte.Detalle);
    }

    // ==========================================
    // PRUEBA 8: PERIODO SIN MOVIMIENTOS
    // ==========================================

    [Fact]
    public async Task ConsultarPeriodoVacio_DevuelveTotalesEnCero()
    {
        await using var prueba = await BasePrueba.CrearAsync();

        prueba.Db.Add(
            NuevaVenta(new DateTime(2026, 12, 4), 1000m));

        await prueba.Db.SaveChangesAsync();

        var servicio =
            new ReporteProduccionVentasService(prueba.Db);

        var reporte = await servicio.ConsultarAsync(
            new DateOnly(2026, 1, 1),
            new DateOnly(2026, 1, 31));

        Assert.Equal(0m, reporte.TotalLitros);
        Assert.Equal(0, reporte.TotalJornadas);
        Assert.Equal(0m, reporte.TotalVentas);
        Assert.Equal(0, reporte.CantidadVentas);
        Assert.Empty(reporte.Detalle);
    }

    // ==========================================
    // PRUEBA 9: CONSULTAR UN SOLO DIA
    // ==========================================

    [Fact]
    public async Task ConsultarUnSoloDia_DevuelveMovimientosDelDia()
    {
        await using var prueba = await BasePrueba.CrearAsync();

        var res = await CrearResAsync(prueba.Db);

        var fecha = new DateTime(2026, 12, 4);

        prueba.Db.AddRange(
            NuevoOrdeno(res.Id, fecha.AddHours(8), 20m),
            NuevaVenta(fecha.AddHours(15), 1500m),
            NuevaVenta(fecha.AddDays(1), 9000m));

        await prueba.Db.SaveChangesAsync();

        var servicio =
            new ReporteProduccionVentasService(prueba.Db);

        var dia = DateOnly.FromDateTime(fecha);

        var reporte = await servicio.ConsultarAsync(dia, dia);

        Assert.Equal(dia, reporte.FechaInicio);
        Assert.Equal(dia, reporte.FechaFin);
        Assert.Equal(20m, reporte.TotalLitros);
        Assert.Equal(1500m, reporte.TotalVentas);
        Assert.Equal(1, reporte.CantidadVentas);
        Assert.Single(reporte.Detalle);
    }

    // ==========================================
    // PRUEBA 10: RECHAZAR FECHAS INVERTIDAS
    // ==========================================

    [Fact]
    public async Task ConsultarFechasInvertidas_EsRechazado()
    {
        await using var prueba = await BasePrueba.CrearAsync();

        var servicio =
            new ReporteProduccionVentasService(prueba.Db);

        await Assert.ThrowsAsync<AppException>(
            () => servicio.ConsultarAsync(Fin, Inicio));
    }

    // ==========================================
    // PRUEBA 11: FECHA INICIAL AUSENTE
    // ==========================================

    [Fact]
    public async Task ConsultarSinFechaInicial_EsRechazado()
    {
        await using var prueba = await BasePrueba.CrearAsync();

        var servicio =
            new ReporteProduccionVentasService(prueba.Db);

        await Assert.ThrowsAsync<AppException>(
            () => servicio.ConsultarAsync(default, Fin));
    }

    // ==========================================
    // PRUEBA 12: FECHA FINAL AUSENTE
    // ==========================================

    [Fact]
    public async Task ConsultarSinFechaFinal_EsRechazado()
    {
        await using var prueba = await BasePrueba.CrearAsync();

        var servicio =
            new ReporteProduccionVentasService(prueba.Db);

        await Assert.ThrowsAsync<AppException>(
            () => servicio.ConsultarAsync(Inicio, default));
    }

    // ==========================================
    // PRUEBA 13: AMBAS FECHAS AUSENTES
    // ==========================================

    [Fact]
    public async Task ConsultarSinAmbasFechas_EsRechazado()
    {
        await using var prueba = await BasePrueba.CrearAsync();

        var servicio =
            new ReporteProduccionVentasService(prueba.Db);

        await Assert.ThrowsAsync<AppException>(
            () => servicio.ConsultarAsync(default, default));
    }

    // ==========================================
    // PRUEBA 14: LIMITES INCLUSIVOS DEL PERIODO
    // ==========================================

    [Fact]
    public async Task ConsultarPeriodo_IncluyePrimerYUltimoInstante()
    {
        await using var prueba = await BasePrueba.CrearAsync();

        var res = await CrearResAsync(prueba.Db);

        var inicio = new DateTime(2026, 12, 1);

        var fin = new DateTime(2027, 1, 1).AddTicks(-1);

        prueba.Db.AddRange(
            NuevoOrdeno(res.Id, inicio, 15m),
            NuevoOrdeno(res.Id, fin, 20m),
            NuevaVenta(inicio, 1000m),
            NuevaVenta(fin, 2000m));

        await prueba.Db.SaveChangesAsync();

        var servicio =
            new ReporteProduccionVentasService(prueba.Db);

        var reporte = await servicio.ConsultarAsync(
            Inicio, Fin);

        Assert.Equal(35m, reporte.TotalLitros);
        Assert.Equal(2, reporte.TotalJornadas);
        Assert.Equal(3000m, reporte.TotalVentas);
        Assert.Equal(2, reporte.CantidadVentas);
        Assert.Equal(2, reporte.Detalle.Count);

        Assert.Equal(Inicio, reporte.Detalle.First().Fecha);
        Assert.Equal(Fin, reporte.Detalle.Last().Fecha);
    }

    // ==========================================
    // PRUEBA 15: CONSERVACION DE REGISTROS
    // ==========================================

    [Fact]
    public async Task ConsultarReporte_NoModificaRegistrosExistentes()
    {
        await using var prueba = await BasePrueba.CrearAsync();

        var res = await CrearResAsync(prueba.Db);

        var fecha = new DateTime(2026, 12, 4);

        prueba.Db.AddRange(
            NuevoOrdeno(res.Id, fecha, 25m),
            NuevaVenta(fecha, 1500m),
            new Costo
            {
                Fecha = fecha,
                Concepto = "Alimentos",
                Importe = 500m
            });

        await prueba.Db.SaveChangesAsync();

        var servicio =
            new ReporteProduccionVentasService(prueba.Db);

        await servicio.ConsultarAsync(Inicio, Fin);
        await servicio.ConsultarAsync(Inicio, Fin);

        // Verificar persistencia con otro contexto.

        await using var consulta =
            new LecheriaDb(prueba.Opciones);

        Assert.Equal(1, await consulta.Set<Res>().CountAsync());
        Assert.Equal(1, await consulta.Set<Ordeno>().CountAsync());
        Assert.Equal(1, await consulta.Set<Venta>().CountAsync());
        Assert.Equal(1, await consulta.Set<Costo>().CountAsync());

        var ordeno = await consulta.Set<Ordeno>().SingleAsync();
        var venta = await consulta.Set<Venta>().SingleAsync();
        var costo = await consulta.Set<Costo>().SingleAsync();

        Assert.Equal(25m, ordeno.CantidadLitros);
        Assert.Equal(1500m, venta.Importe);
        Assert.Equal(500m, costo.Importe);

        Assert.Equal(fecha, ordeno.FechaOrdeno);
        Assert.Equal(fecha, venta.Fecha);
        Assert.Equal(fecha, costo.Fecha);
    }

    // ==========================================
    // CREAR RES DE PRUEBA
    // ==========================================

    private static async Task<Res> CrearResAsync(LecheriaDb db)
    {
        var res = new Res
        {
            Codigo = "HU20-RES-001",
            Raza = "Holstein",
            Sexo = Sexo.Hembra,
            FechaNacimiento = new DateOnly(2019, 1, 1),
            Peso = 450m,
            Estado = EstadoRes.Activa
        };

        db.Add(res);

        await db.SaveChangesAsync();

        return res;
    }

    // ==========================================
    // CREAR ORDEÑO DE PRUEBA
    // ==========================================

    private static Ordeno NuevoOrdeno(
        int resId,
        DateTime fecha,
        decimal litros) => new()
        {
            ResId = resId,
            FechaOrdeno = fecha,
            CantidadLitros = litros
        };

    // ==========================================
    // CREAR VENTA DE PRUEBA
    // ==========================================

    private static Venta NuevaVenta(
        DateTime fecha,
        decimal importe) => new()
        {
            Fecha = fecha,
            Producto = "Leche",
            Cantidad = 10m,
            Importe = importe
        };

    // ==========================================
    // BASE DE DATOS TEMPORAL E INDEPENDIENTE
    // ==========================================

    private sealed class BasePrueba : IAsyncDisposable
    {
        public LecheriaDb Db { get; }

        public DbContextOptions<LecheriaDb> Opciones { get; }

        private readonly string nombreBaseTemporal;

        private BasePrueba(
            LecheriaDb db,
            DbContextOptions<LecheriaDb> opciones,
            string nombreBaseTemporal)
        {
            Db = db;
            Opciones = opciones;
            this.nombreBaseTemporal = nombreBaseTemporal;
        }

        public static async Task<BasePrueba> CrearAsync()
        {
            var conexion = Environment.GetEnvironmentVariable(
                "Lecheria__SqlServerPruebas")
                ?? throw new InvalidOperationException(
                    "Configure Lecheria__SqlServerPruebas.");

            var nombreTemporal =
                $"LecheriaPruebas_HU20_{Guid.NewGuid():N}";

            var builder = new SqlConnectionStringBuilder(conexion)
            {
                InitialCatalog = nombreTemporal,
                AttachDBFilename = string.Empty
            };

            var opciones =
                new DbContextOptionsBuilder<LecheriaDb>()
                    .UseSqlServer(builder.ConnectionString)
                    .Options;

            var db = new LecheriaDb(opciones);

            var prueba = new BasePrueba(
                db, opciones, nombreTemporal);

            try
            {
                await db.Database.MigrateAsync();

                return prueba;
            }
            catch
            {
                await prueba.DisposeAsync();
                throw;
            }
        }

        public async ValueTask DisposeAsync()
        {
            try
            {
                // Protección adicional: eliminar únicamente
                // la base temporal creada para esta prueba.

                var nombreActual =
                    Db.Database.GetDbConnection().Database;

                if (!nombreActual.StartsWith(
                        "LecheriaPruebas_HU20_",
                        StringComparison.Ordinal) ||
                    !string.Equals(
                        nombreActual,
                        nombreBaseTemporal,
                        StringComparison.Ordinal))
                {
                    throw new InvalidOperationException(
                        "No se permite eliminar una base de datos externa.");
                }

                await Db.Database.EnsureDeletedAsync();
            }
            finally
            {
                await Db.DisposeAsync();
            }
        }
    }
}