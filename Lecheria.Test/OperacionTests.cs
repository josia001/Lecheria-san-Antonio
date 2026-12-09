using Lecheria.Application.Dtos;
using Lecheria.Application.DTOs.Alimentacion;
using Lecheria.Application.DTOs.Ordeno;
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

public class OperacionTests
{
    // ==========================================
    // HU-03: REGISTRAR UNA RES
    // ==========================================

    [Fact]
    public async Task Registrar_persiste_la_ficha_completa_y_normaliza_los_textos()
    {
        await using var basePrueba = await BasePrueba.CrearAsync();

        var servicio = new ResService(
            new ResRepositorio(basePrueba.Db));

        var solicitud = SolicitudValida();

        solicitud.Codigo = " RES-001 ";
        solicitud.Raza = " Holstein ";

        var registrada =
            await servicio.RegistrarAsync(solicitud);

        await using var otraConexion =
            new LecheriaDb(basePrueba.Opciones);

        var consulta = new ResService(
            new ResRepositorio(otraConexion));

        var ficha =
            await consulta.ObtenerPorIdAsync(registrada.Id);

        Assert.True(ficha.Id > 0);
        Assert.Equal("RES-001", ficha.Codigo);
        Assert.Equal("Holstein", ficha.Raza);
        Assert.Equal(Sexo.Hembra, ficha.Sexo);
        Assert.Equal(solicitud.FechaNacimiento, ficha.FechaNacimiento);
        Assert.Equal(450.125m, ficha.Peso);
        Assert.Equal(EstadoRes.Activa, ficha.Estado);
        Assert.Equal(3, ficha.EdadAnios);

        Assert.Equal(
            1,
            await otraConexion.Set<Res>().CountAsync());
    }

    [Theory]
    [InlineData("RES-001")]
    [InlineData("res-001")]
    [InlineData(" RES-001 ")]
    public async Task Registrar_rechaza_codigos_duplicados_sin_agregar_otra_res(
        string codigo)
    {
        await using var basePrueba =
            await BasePrueba.CrearAsync();

        var servicio = new ResService(
            new ResRepositorio(basePrueba.Db));

        var original =
            await servicio.RegistrarAsync(SolicitudValida());

        var repetida = SolicitudValida();

        repetida.Codigo = codigo;

        await Assert.ThrowsAsync<AppException>(
            () => servicio.RegistrarAsync(repetida));

        Assert.Equal(
            1,
            await basePrueba.Db.Set<Res>().CountAsync());

        Assert.Equal(
            "RES-001",
            (await servicio.ObtenerPorIdAsync(original.Id)).Codigo);
    }

    [Fact]
    public async Task Registrar_rechaza_datos_invalidos_sin_guardarlos()
    {
        await using var basePrueba =
            await BasePrueba.CrearAsync();

        var servicio = new ResService(
            new ResRepositorio(basePrueba.Db));

        var casos = new Dictionary<string, Action<CrearResRequest>>
        {
            ["código nulo"] =
                solicitud => solicitud.Codigo = null!,

            ["código vacío"] =
                solicitud => solicitud.Codigo = " ",

            ["código demasiado largo"] =
                solicitud => solicitud.Codigo =
                    new string('X', Res.LongitudMaximaCodigo + 1),

            ["raza nula"] =
                solicitud => solicitud.Raza = null!,

            ["raza vacía"] =
                solicitud => solicitud.Raza = " ",

            ["sexo sin seleccionar"] =
                solicitud => solicitud.Sexo = 0,

            ["sexo desconocido"] =
                solicitud => solicitud.Sexo = (Sexo)999,

            ["estado sin seleccionar"] =
                solicitud => solicitud.Estado = 0,

            ["estado desconocido"] =
                solicitud => solicitud.Estado = (EstadoRes)999,

            ["fecha sin seleccionar"] =
                solicitud => solicitud.FechaNacimiento = default,

            ["fecha futura"] =
                solicitud => solicitud.FechaNacimiento =
                    DateOnly.FromDateTime(DateTime.Today).AddDays(1),

            ["peso cero"] =
                solicitud => solicitud.Peso = 0,

            ["peso negativo"] =
                solicitud => solicitud.Peso = -1
        };

        foreach (var (nombre, invalidar) in casos)
        {
            var solicitud = SolicitudValida();

            invalidar(solicitud);

            var error = await Record.ExceptionAsync(
                () => servicio.RegistrarAsync(solicitud));

            Assert.True(
                error is AppException,
                $"El caso {nombre} debe producir un error de validación.");

            Assert.Equal(
                0,
                await basePrueba.Db.Set<Res>().CountAsync());
        }
    }

    // ==========================================
    // HU-04: CONSULTAR FICHA DE UNA RES
    // ==========================================

    [Fact]
    public async Task Obtener_ficha_inexistente_produce_no_encontrado()
    {
        await using var basePrueba =
            await BasePrueba.CrearAsync();

        var servicio = new ResService(
            new ResRepositorio(basePrueba.Db));

        await Assert.ThrowsAsync<NoEncontradoException>(
            () => servicio.ObtenerPorIdAsync(1));
    }

    // ==========================================
    // HU-08: REGISTRAR EVENTOS SANITARIOS
    // ==========================================

    [Fact]
    public async Task Registrar_eventos_sanitarios_conserva_las_reses_de_una_base_anterior()
    {
        await using var basePrueba =
            await BasePrueba.CrearAsync(esquemaAnterior: true);

        var reses = new ResRepositorio(basePrueba.Db);

        var res = await new ResService(reses)
            .RegistrarAsync(SolicitudValida());

        await basePrueba.Db.InicializarAsync();
        await basePrueba.Db.InicializarAsync();

        var eventos = new EventoSanitarioService(
            reses,
            new Repositorio<EventoSanitario>(basePrueba.Db));

        await using var otraConexion =
            new LecheriaDb(basePrueba.Opciones);

        var consulta = new EventoSanitarioService(
            new ResRepositorio(otraConexion),
            new Repositorio<EventoSanitario>(otraConexion));

        var fecha = new DateOnly(2026, 11, 1);

        foreach (var tipo in Enum.GetValues<TipoEventoSanitario>())
        {
            var registro = await eventos.RegistrarAsync(
                res.Id,
                new RegistrarEventoSanitarioRequest
                {
                    Tipo = tipo,
                    Fecha = fecha,
                    Descripcion = " Atención registrada "
                });

            var guardado =
                await consulta.ObtenerAsync(res.Id, registro.Id);

            Assert.Equal(tipo, guardado.Tipo);

            Assert.Equal(
                fecha,
                DateOnly.FromDateTime(guardado.Fecha));

            Assert.Equal(
                "Atención registrada",
                guardado.Descripcion);

            await Assert.ThrowsAsync<NoEncontradoException>(
                () => consulta.ObtenerAsync(
                    int.MaxValue,
                    registro.Id));
        }

        var solicitud = new RegistrarEventoSanitarioRequest
        {
            Tipo = TipoEventoSanitario.Observacion,
            Fecha = fecha,
            Descripcion = "Descripción válida"
        };

        await Assert.ThrowsAsync<NoEncontradoException>(
            () => eventos.RegistrarAsync(
                int.MaxValue,
                solicitud));

        await Assert.ThrowsAsync<AppException>(
            () => eventos.RegistrarAsync(
                res.Id,
                new RegistrarEventoSanitarioRequest
                {
                    Tipo = solicitud.Tipo,
                    Descripcion = solicitud.Descripcion
                }));

        Assert.Equal(
            "RES-001",
            (await otraConexion.Set<Res>().SingleAsync()).Codigo);

        Assert.Equal(
            3,
            await otraConexion.Set<EventoSanitario>().CountAsync());
    }

    [Fact]
    public async Task Migraciones_permiten_registrar_y_consultar_eventos_sanitarios()
    {
        await using var basePrueba =
            await BasePrueba.CrearAsync(aplicarMigraciones: true);

        var reses = new ResRepositorio(basePrueba.Db);

        var res = await new ResService(reses)
            .RegistrarAsync(SolicitudValida());

        var eventos = new EventoSanitarioService(
            reses,
            new Repositorio<EventoSanitario>(basePrueba.Db));

        var evento = await eventos.RegistrarAsync(
            res.Id,
            new RegistrarEventoSanitarioRequest
            {
                Tipo = TipoEventoSanitario.Vacuna,
                Fecha = new DateOnly(2026, 11, 18),
                Descripcion = "Vacuna registrada"
            });

        await basePrueba.Db.Database.MigrateAsync();

        Assert.Empty(
            await basePrueba.Db.Database.GetPendingMigrationsAsync());

        Assert.False(
            basePrueba.Db.Database.HasPendingModelChanges());

        Assert.Equal(
            res.Id,
            (await eventos.ObtenerAsync(res.Id, evento.Id)).ResId);
    }

    // ==========================================
    // HU-11 Y HU-12: GESTACIÓN, PARTO Y CRÍAS
    // ==========================================

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Gestacion_registra_gemelos_y_conserva_la_madre(
        bool usarMigraciones)
    {
        await using var prueba =
            await BasePrueba.CrearAsync(
                esquemaAnterior: !usarMigraciones,
                aplicarMigraciones: usarMigraciones);

        var reses = new ResRepositorio(prueba.Db);

        var madre = await new ResService(reses)
            .RegistrarAsync(SolicitudValida());

        if (!usarMigraciones)
        {
            await prueba.Db.InicializarAsync();
            await prueba.Db.InicializarAsync();
        }

        var servicio = new GestacionService(
            new GestacionRepositorio(prueba.Db),
            reses);

        var hoy = DateOnly.FromDateTime(DateTime.Today);

        var solicitud = new IniciarGestacion(
            madre.Id,
            hoy.AddMonths(-9),
            hoy.AddDays(3));

        var g = await servicio.IniciarAsync(solicitud);

        await Assert.ThrowsAsync<AppException>(
            () => servicio.IniciarAsync(solicitud));

        await servicio.ControlAsync(
            g.Id,
            new RegistrarControl(
                hoy.AddDays(-2),
                "Control registrado"));

        var ternera = new DatosCria(
            "HU12-A",
            "Holstein",
            Sexo.Hembra,
            31);

        var parto = new RegistrarParto(
            hoy,
            "Gemelos",
            [ternera, ternera]);

        await Assert.ThrowsAsync<AppException>(
            () => servicio.PartoAsync(g.Id, parto));

        Assert.Equal(
            1,
            await prueba.Db.Set<Res>().CountAsync());

        await servicio.PartoAsync(
            g.Id,
            parto with
            {
                Crias =
                [
                    ternera,
                    ternera with
                    {
                        Codigo = "HU12-B",
                        Sexo = Sexo.Macho
                    }
                ]
            });

        await Assert.ThrowsAsync<AppException>(
            () => servicio.PartoAsync(g.Id, parto));

        await Assert.ThrowsAsync<AppException>(
            () => servicio.ControlAsync(
                g.Id,
                new RegistrarControl(hoy, "Tardío")));

        await using var lectura =
            new LecheriaDb(prueba.Opciones);

        var consulta = new GestacionService(
            new GestacionRepositorio(lectura),
            new ResRepositorio(lectura));

        var ficha = Assert.Single(
            await consulta.HistorialAsync(madre.Id));

        Assert.Equal("Finalizada", ficha.Estado);
        Assert.Equal(hoy, ficha.FechaParto);
        Assert.Single(ficha.Controles);
        Assert.Equal(2, ficha.Crias.Count);

        Assert.All(
            ficha.Crias,
            cria => Assert.True(cria.ResId > 0));

        Assert.Equal(
            3,
            await lectura.Set<Res>().CountAsync());
    }

    // ==========================================
    // HU-07: CONSULTAR HISTORIAL DE ALIMENTACIÓN
    // PRUEBA 1: HISTORIAL, ORDEN Y UNIDADES
    // ==========================================

    [Fact]
    public async Task Alimentacion_consulta_historial_ordenado_y_conserva_unidades()
    {
        await using var prueba =
            await BasePrueba.CrearAsync();

        var servicioRes = new ResService(
            new ResRepositorio(prueba.Db));

        var res = await servicioRes.RegistrarAsync(
            SolicitudValida());

        // Registrar otra res para comprobar que
        // los historiales no se mezclan.

        var solicitudOtra = SolicitudValida();

        solicitudOtra.Codigo = "RES-002";

        var otraRes =
            await servicioRes.RegistrarAsync(solicitudOtra);

        var servicio =
            new AlimentacionService(prueba.Db);

        // Registrar suministros en desorden.

        await servicio.RegistrarAsync(new AlimentacionDto
        {
            ResId = res.Id,
            TipoAlimento = "Melaza",
            Cantidad = 3,
            UnidadMedida = "L",
            FechaSuministro =
                new DateTime(2026, 12, 3, 16, 0, 0)
        });

        await servicio.RegistrarAsync(new AlimentacionDto
        {
            ResId = res.Id,
            TipoAlimento = "Concentrado",
            Cantidad = 5,
            UnidadMedida = "kg",
            FechaSuministro =
                new DateTime(2026, 11, 18, 15, 0, 0)
        });

        await servicio.RegistrarAsync(new AlimentacionDto
        {
            ResId = res.Id,
            TipoAlimento = "Heno",
            Cantidad = 10,
            UnidadMedida = "lb",
            FechaSuministro =
                new DateTime(2026, 12, 1, 8, 0, 0)
        });

        await servicio.RegistrarAsync(new AlimentacionDto
        {
            ResId = otraRes.Id,
            TipoAlimento = "Pasto",
            Cantidad = 20,
            UnidadMedida = "kg",
            FechaSuministro =
                new DateTime(2026, 12, 2)
        });

        // Consultar desde otra conexión.

        await using var lectura =
            new LecheriaDb(prueba.Opciones);

        var consulta =
            new AlimentacionService(lectura);

        var historial =
            await consulta.ConsultarHistorialAsync(res.Id);

        // Verificar cantidad de registros.

        Assert.Equal(3, historial.Count);

        // Verificar que pertenecen a la res consultada.

        Assert.All(
            historial,
            registro => Assert.Equal(
                res.Id,
                registro.ResId));

        // Verificar orden cronológico.

        Assert.Equal(
            "Concentrado",
            historial[0].TipoAlimento);

        Assert.Equal(
            "Heno",
            historial[1].TipoAlimento);

        Assert.Equal(
            "Melaza",
            historial[2].TipoAlimento);

        // Verificar cantidades y unidades independientes.

        Assert.Equal(5m, historial[0].Cantidad);
        Assert.Equal("kg", historial[0].UnidadMedida);

        Assert.Equal(10m, historial[1].Cantidad);
        Assert.Equal("lb", historial[1].UnidadMedida);

        Assert.Equal(3m, historial[2].Cantidad);
        Assert.Equal("L", historial[2].UnidadMedida);

        // Verificar que la consulta no elimina registros.

        Assert.Equal(
            4,
            await lectura.Alimentaciones.CountAsync());
    }

    // ==========================================
    // HU-07: PRUEBA 2
    // FILTROS POR FECHA INICIAL Y FINAL
    // ==========================================

    [Fact]
    public async Task Alimentacion_filtra_por_fecha_inicial_y_final()
    {
        await using var prueba =
            await BasePrueba.CrearAsync();

        var res = await new ResService(
            new ResRepositorio(prueba.Db))
            .RegistrarAsync(SolicitudValida());

        var servicio =
            new AlimentacionService(prueba.Db);

        DateTime[] fechas =
        {
            new DateTime(2026, 11, 17, 23, 59, 59),
            new DateTime(2026, 11, 18, 0, 0, 0),
            new DateTime(2026, 11, 24, 23, 59, 59),
            new DateTime(2026, 11, 25, 0, 0, 0),
            new DateTime(2026, 12, 1, 8, 0, 0)
        };

        foreach (var fecha in fechas)
        {
            await servicio.RegistrarAsync(
                new AlimentacionDto
                {
                    ResId = res.Id,
                    TipoAlimento = "Concentrado",
                    Cantidad = 5,
                    UnidadMedida = "kg",
                    FechaSuministro = fecha
                });
        }

        var inicio = new DateTime(2026, 11, 18);

        var fin = new DateTime(2026, 11, 24);

        // Filtrar por ambas fechas.

        var historial =
            await servicio.ConsultarHistorialAsync(
                res.Id,
                inicio,
                fin);

        Assert.Equal(2, historial.Count);

        Assert.Equal(
            fechas[1],
            historial[0].FechaSuministro);

        Assert.Equal(
            fechas[2],
            historial[1].FechaSuministro);

        // Filtrar únicamente por fecha inicial.

        var desde =
            await servicio.ConsultarHistorialAsync(
                res.Id,
                inicio,
                null);

        Assert.Equal(4, desde.Count);

        // Filtrar únicamente por fecha final.

        var hasta =
            await servicio.ConsultarHistorialAsync(
                res.Id,
                null,
                fin);

        Assert.Equal(3, hasta.Count);
    }

    // ==========================================
    // HU-07: PRUEBA 3
    // RES INEXISTENTE
    // ==========================================

    [Fact]
    public async Task Alimentacion_res_inexistente_produce_no_encontrado()
    {
        await using var prueba =
            await BasePrueba.CrearAsync();

        var servicio =
            new AlimentacionService(prueba.Db);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => servicio.ConsultarHistorialAsync(
                int.MaxValue));
    }

    // ==========================================
    // HU-07: PRUEBA 4
    // PERÍODO DE FECHAS INVÁLIDO
    // ==========================================

    [Fact]
    public async Task Alimentacion_rechaza_periodos_invalidos()
    {
        await using var prueba =
            await BasePrueba.CrearAsync();

        var res = await new ResService(
            new ResRepositorio(prueba.Db))
            .RegistrarAsync(SolicitudValida());

        var servicio =
            new AlimentacionService(prueba.Db);

        await Assert.ThrowsAsync<ArgumentException>(
            () => servicio.ConsultarHistorialAsync(
                res.Id,
                new DateTime(2026, 12, 3),
                new DateTime(2026, 11, 18)));
    }

    // ==========================================
    // HU-07: PRUEBA 5
    // RES SIN SUMINISTROS REGISTRADOS
    // ==========================================

    [Fact]
    public async Task Alimentacion_res_sin_suministros_devuelve_lista_vacia()
    {
        await using var prueba =
            await BasePrueba.CrearAsync();

        var res = await new ResService(
            new ResRepositorio(prueba.Db))
            .RegistrarAsync(SolicitudValida());

        var servicio =
            new AlimentacionService(prueba.Db);

        var historial =
            await servicio.ConsultarHistorialAsync(res.Id);

        Assert.Empty(historial);
    }

    // ==========================================
    // HU-14: REGISTRAR UNA JORNADA DE ORDEÑO
    // ==========================================

    private static RegistrarOrdenoDto SolicitudOrdeno(int resId) => new()
    {
        ResId = resId,
        FechaOrdeno = new DateTime(2026, 12, 4, 6, 30, 0),
        CantidadLitros = 12.5m
    };

    [Fact]
    public async Task Ordeno_registra_y_persiste_produccion_asociada_a_la_vaca()
    {
        await using var prueba = await BasePrueba.CrearAsync();
        var res = await new ResService(new ResRepositorio(prueba.Db))
            .RegistrarAsync(SolicitudValida());
        var solicitud = SolicitudOrdeno(res.Id);

        var resultado = await new OrdenoService(prueba.Db)
            .RegistrarAsync(solicitud);

        await using var lectura = new LecheriaDb(prueba.Opciones);
        var guardado = await lectura.Ordenos
            .Include(o => o.Res).SingleAsync();

        Assert.True(resultado.Id > 0);
        Assert.Equal(resultado.Id, guardado.Id);
        Assert.Equal(res.Id, resultado.ResId);
        Assert.Equal(res.Id, guardado.ResId);
        Assert.Equal(res.Codigo, resultado.CodigoRes);
        Assert.Equal(res.Codigo, guardado.Res.Codigo);
        Assert.Equal(solicitud.FechaOrdeno!.Value, resultado.FechaOrdeno);
        Assert.Equal(resultado.FechaOrdeno, guardado.FechaOrdeno);
        Assert.Equal(12.5m, resultado.CantidadLitros);
        Assert.Equal(12.5m, guardado.CantidadLitros);
    }

    [Fact]
    public async Task Ordeno_rechaza_res_inexistente()
    {
        await using var prueba = await BasePrueba.CrearAsync();
        var servicio = new OrdenoService(prueba.Db);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => servicio.RegistrarAsync(SolicitudOrdeno(int.MaxValue)));

        Assert.Empty(await prueba.Db.Ordenos.ToListAsync());
    }

    [Fact]
    public async Task Ordeno_rechaza_animal_macho()
    {
        await using var prueba = await BasePrueba.CrearAsync();
        var solicitudRes = SolicitudValida();
        solicitudRes.Sexo = Sexo.Macho;
        var res = await new ResService(new ResRepositorio(prueba.Db))
            .RegistrarAsync(solicitudRes);

        var error = await Assert.ThrowsAsync<ArgumentException>(
            () => new OrdenoService(prueba.Db)
                .RegistrarAsync(SolicitudOrdeno(res.Id)));

        Assert.Contains("vaca", error.Message);
        Assert.Empty(await prueba.Db.Ordenos.ToListAsync());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task Ordeno_rechaza_cantidades_no_positivas(int cantidad)
    {
        await using var prueba = await BasePrueba.CrearAsync();
        var res = await new ResService(new ResRepositorio(prueba.Db))
            .RegistrarAsync(SolicitudValida());
        var solicitud = SolicitudOrdeno(res.Id);
        solicitud.CantidadLitros = cantidad;

        await Assert.ThrowsAsync<ArgumentException>(
            () => new OrdenoService(prueba.Db).RegistrarAsync(solicitud));

        Assert.Empty(await prueba.Db.Ordenos.ToListAsync());
    }

    [Fact]
    public async Task Ordeno_rechaza_fecha_no_proporcionada()
    {
        await using var prueba = await BasePrueba.CrearAsync();
        var res = await new ResService(new ResRepositorio(prueba.Db))
            .RegistrarAsync(SolicitudValida());
        var solicitud = SolicitudOrdeno(res.Id);
        solicitud.FechaOrdeno = null;

        await Assert.ThrowsAsync<ArgumentException>(
            () => new OrdenoService(prueba.Db).RegistrarAsync(solicitud));

        Assert.Empty(await prueba.Db.Ordenos.ToListAsync());
    }

    [Fact]
    public async Task Ordeno_registra_diferentes_jornadas_de_una_vaca()
    {
        await using var prueba = await BasePrueba.CrearAsync();
        var res = await new ResService(new ResRepositorio(prueba.Db))
            .RegistrarAsync(SolicitudValida());
        var servicio = new OrdenoService(prueba.Db);
        var primera = SolicitudOrdeno(res.Id);
        var segunda = SolicitudOrdeno(res.Id);
        segunda.FechaOrdeno = primera.FechaOrdeno!.Value.AddHours(10);
        segunda.CantidadLitros = 10.75m;

        var a = await servicio.RegistrarAsync(primera);
        var b = await servicio.RegistrarAsync(segunda);

        await using var lectura = new LecheriaDb(prueba.Opciones);
        var jornadas = await lectura.Ordenos
            .OrderBy(o => o.FechaOrdeno).ToListAsync();

        Assert.NotEqual(a.Id, b.Id);
        Assert.Equal(2, jornadas.Count);
        Assert.All(jornadas, o => Assert.Equal(res.Id, o.ResId));
        Assert.Equal(primera.FechaOrdeno!.Value, jornadas[0].FechaOrdeno);
        Assert.Equal(segunda.FechaOrdeno!.Value, jornadas[1].FechaOrdeno);
        Assert.Equal(23.25m, jornadas.Sum(o => o.CantidadLitros));
    }

    [Fact]
    public async Task Ordeno_rechaza_precision_y_limite_invalidos()
    {
        await using var prueba = await BasePrueba.CrearAsync();
        var res = await new ResService(new ResRepositorio(prueba.Db))
            .RegistrarAsync(SolicitudValida());
        var servicio = new OrdenoService(prueba.Db);

        foreach (var cantidad in new[] { 1.12345m, 0.00001m, 100000000000000m })
        {
            var solicitud = SolicitudOrdeno(res.Id);
            solicitud.CantidadLitros = cantidad;
            await Assert.ThrowsAsync<ArgumentException>(
                () => servicio.RegistrarAsync(solicitud));
        }

        Assert.Empty(await prueba.Db.Ordenos.ToListAsync());
    }

    [Fact]
    public async Task Ordeno_migracion_actualiza_esquema_y_conserva_res_existente()
    {
        await using var prueba = await BasePrueba.CrearAsync(
            aplicarMigraciones: true,
            migracionObjetivo: "20261130000000_SeguimientoGestacion");

        var res = await RegistrarResEnEsquemaAnteriorAsync(prueba.Db);

        await prueba.Db.Database.MigrateAsync();

        Assert.Empty(await prueba.Db.Database.GetPendingMigrationsAsync());
        Assert.False(prueba.Db.Database.HasPendingModelChanges());

        var registro = await new OrdenoService(prueba.Db)
            .RegistrarAsync(SolicitudOrdeno(res.Id));

        await using var lectura = new LecheriaDb(prueba.Opciones);
        Assert.Equal(res.Codigo, (await lectura.Set<Res>().SingleAsync()).Codigo);
        Assert.Equal(registro.Id, (await lectura.Ordenos.SingleAsync()).Id);
    }

    [Fact]
    public async Task Ordeno_inicializacion_repetida_conserva_registros_y_admite_migracion()
    {
        await using var prueba = await BasePrueba.CrearAsync(
            aplicarMigraciones: true,
            migracionObjetivo: "20261130000000_SeguimientoGestacion");

        var res = await RegistrarResEnEsquemaAnteriorAsync(prueba.Db);

        await prueba.Db.InicializarAsync();
        var registro = await new OrdenoService(prueba.Db)
            .RegistrarAsync(SolicitudOrdeno(res.Id));
        await prueba.Db.InicializarAsync();

        // La tabla ya existe: la migración no debe intentar recrearla.
        await prueba.Db.Database.MigrateAsync();

        await using var lectura = new LecheriaDb(prueba.Opciones);
        Assert.Empty(await lectura.Database.GetPendingMigrationsAsync());
        Assert.Equal(res.Id, (await lectura.Set<Res>().SingleAsync()).Id);
        var guardado = await lectura.Ordenos.SingleAsync();
        Assert.Equal(registro.Id, guardado.Id);
        Assert.Equal(12.5m, guardado.CantidadLitros);
    }

    // ==========================================
    // HU-15: CONSULTAR PRODUCCIÓN POR PERÍODO
    // ==========================================

    private static async Task<(int ResId, int OtraResId)>
        PrepararProduccionHu15Async(LecheriaDb db)
    {
        var servicioRes = new ResService(new ResRepositorio(db));
        var primera = await servicioRes.RegistrarAsync(SolicitudValida());
        var solicitudOtra = SolicitudValida();
        solicitudOtra.Codigo = "RES-002";
        var segunda = await servicioRes.RegistrarAsync(solicitudOtra);
        var servicio = new OrdenoService(db);

        // Datos deliberadamente desordenados, dos animales y varios períodos.
        var jornadas = new (int ResId, DateTime Fecha, decimal Litros)[]
        {
            (primera.Id, new DateTime(2026, 12, 7, 0, 0, 0), 6m),
            (primera.Id, new DateTime(2026, 12, 1, 23, 59, 59), 3.25m),
            (segunda.Id, new DateTime(2026, 12, 1, 12, 0, 0), 20m),
            (primera.Id, new DateTime(2026, 11, 30, 23, 59, 59), 10m),
            (primera.Id, new DateTime(2027, 1, 1, 8, 0, 0), 5m),
            (primera.Id, new DateTime(2026, 12, 6, 23, 59, 59), 8m),
            (primera.Id, new DateTime(2026, 12, 1, 0, 0, 0), 12.5m),
            (primera.Id, new DateTime(2026, 12, 28, 8, 0, 0), 4m)
        };

        foreach (var jornada in jornadas)
        {
            await servicio.RegistrarAsync(new RegistrarOrdenoDto
            {
                ResId = jornada.ResId,
                FechaOrdeno = jornada.Fecha,
                CantidadLitros = jornada.Litros
            });
        }

        return (primera.Id, segunda.Id);
    }

    [Fact]
    public async Task Produccion_consulta_general_sin_filtros()
    {
        await using var prueba = await BasePrueba.CrearAsync();
        await PrepararProduccionHu15Async(prueba.Db);
        await using var lectura = new LecheriaDb(prueba.Opciones);
        var resultado = await new OrdenoService(lectura)
            .ConsultarResumenAsync(new ConsultaProduccionDto());

        Assert.Null(resultado.ResId);
        Assert.Null(resultado.FechaInicio);
        Assert.Null(resultado.FechaFin);
        Assert.Equal("dia", resultado.AgruparPor);
        Assert.Equal(8, resultado.TotalJornadas);
        Assert.Equal(68.75m, resultado.TotalLitros);
        Assert.Equal(6, resultado.Resumen.Count);
        Assert.Equal(8, await lectura.Ordenos.CountAsync());
    }

    [Fact]
    public async Task Produccion_filtra_sin_mezclar_animales()
    {
        await using var prueba = await BasePrueba.CrearAsync();
        var ids = await PrepararProduccionHu15Async(prueba.Db);
        var servicio = new OrdenoService(prueba.Db);
        var primera = await servicio.ConsultarResumenAsync(
            new ConsultaProduccionDto { ResId = ids.ResId });
        var segunda = await servicio.ConsultarResumenAsync(
            new ConsultaProduccionDto { ResId = ids.OtraResId });

        Assert.Equal((int?)ids.ResId, primera.ResId);
        Assert.Equal(7, primera.TotalJornadas);
        Assert.Equal(48.75m, primera.TotalLitros);
        Assert.Equal((int?)ids.OtraResId, segunda.ResId);
        Assert.Equal(1, segunda.TotalJornadas);
        Assert.Equal(20m, segunda.TotalLitros);
        Assert.Equal("2026-12-01", Assert.Single(segunda.Resumen).Periodo);
    }

    [Fact]
    public async Task Produccion_filtra_fechas_con_limites_inclusivos()
    {
        await using var prueba = await BasePrueba.CrearAsync();
        var ids = await PrepararProduccionHu15Async(prueba.Db);
        var servicio = new OrdenoService(prueba.Db);
        var inicio = new DateTime(2026, 12, 1);
        var fin = new DateTime(2026, 12, 6);
        var resultado = await servicio.ConsultarResumenAsync(
            new ConsultaProduccionDto
            {
                ResId = ids.ResId,
                FechaInicio = inicio,
                FechaFin = fin
            });

        Assert.Equal((DateTime?)inicio, resultado.FechaInicio);
        Assert.Equal((DateTime?)fin, resultado.FechaFin);
        Assert.Equal(3, resultado.TotalJornadas);
        Assert.Equal(23.75m, resultado.TotalLitros);
        Assert.Equal(new[] { "2026-12-01", "2026-12-06" },
            resultado.Resumen.Select(r => r.Periodo).ToArray());

        var desde = await servicio.ConsultarResumenAsync(
            new ConsultaProduccionDto { ResId = ids.ResId, FechaInicio = inicio });
        var hasta = await servicio.ConsultarResumenAsync(
            new ConsultaProduccionDto { ResId = ids.ResId, FechaFin = fin });
        Assert.Equal(6, desde.TotalJornadas);
        Assert.Equal(38.75m, desde.TotalLitros);
        Assert.Equal(4, hasta.TotalJornadas);
        Assert.Equal(33.75m, hasta.TotalLitros);
    }

    [Fact]
    public async Task Produccion_agrupa_por_dia_en_orden_cronologico()
    {
        await using var prueba = await BasePrueba.CrearAsync();
        var ids = await PrepararProduccionHu15Async(prueba.Db);
        var resultado = await new OrdenoService(prueba.Db)
            .ConsultarResumenAsync(new ConsultaProduccionDto
            { ResId = ids.ResId, AgruparPor = "dia" });

        Assert.Equal(new[] { "2026-11-30", "2026-12-01", "2026-12-06",
            "2026-12-07", "2026-12-28", "2027-01-01" },
            resultado.Resumen.Select(r => r.Periodo).ToArray());
        Assert.Equal(new[] { 1, 2, 1, 1, 1, 1 },
            resultado.Resumen.Select(r => r.TotalJornadas).ToArray());
        Assert.Equal(new[] { 10m, 15.75m, 8m, 6m, 4m, 5m },
            resultado.Resumen.Select(r => r.TotalLitros).ToArray());
    }

    [Fact]
    public async Task Produccion_agrupa_por_semana_iso_incluyendo_cambio_de_anio()
    {
        await using var prueba = await BasePrueba.CrearAsync();
        var ids = await PrepararProduccionHu15Async(prueba.Db);
        var resultado = await new OrdenoService(prueba.Db)
            .ConsultarResumenAsync(new ConsultaProduccionDto
            { ResId = ids.ResId, AgruparPor = "semana" });

        Assert.Equal("semana", resultado.AgruparPor);
        Assert.Equal(new[] { "2026-W49", "2026-W50", "2026-W53" },
            resultado.Resumen.Select(r => r.Periodo).ToArray());
        Assert.Equal(new[] { 4, 1, 2 },
            resultado.Resumen.Select(r => r.TotalJornadas).ToArray());
        Assert.Equal(new[] { 33.75m, 6m, 9m },
            resultado.Resumen.Select(r => r.TotalLitros).ToArray());
    }

    [Fact]
    public async Task Produccion_agrupa_por_mes_y_anio()
    {
        await using var prueba = await BasePrueba.CrearAsync();
        var ids = await PrepararProduccionHu15Async(prueba.Db);
        var resultado = await new OrdenoService(prueba.Db)
            .ConsultarResumenAsync(new ConsultaProduccionDto
            { ResId = ids.ResId, AgruparPor = "mes" });

        Assert.Equal("mes", resultado.AgruparPor);
        Assert.Equal(new[] { "2026-11", "2026-12", "2027-01" },
            resultado.Resumen.Select(r => r.Periodo).ToArray());
        Assert.Equal(new[] { 1, 5, 1 },
            resultado.Resumen.Select(r => r.TotalJornadas).ToArray());
        Assert.Equal(new[] { 10m, 33.75m, 5m },
            resultado.Resumen.Select(r => r.TotalLitros).ToArray());
    }

    [Fact]
    public async Task Produccion_conserva_totales_en_todas_las_agrupaciones()
    {
        await using var prueba = await BasePrueba.CrearAsync();
        await PrepararProduccionHu15Async(prueba.Db);
        var servicio = new OrdenoService(prueba.Db);
        foreach (var agrupacion in new[] { "dia", "semana", "mes" })
        {
            var resultado = await servicio.ConsultarResumenAsync(
                new ConsultaProduccionDto { AgruparPor = agrupacion });
            Assert.Equal(8, resultado.TotalJornadas);
            Assert.Equal(68.75m, resultado.TotalLitros);
            Assert.Equal(resultado.TotalJornadas,
                resultado.Resumen.Sum(r => r.TotalJornadas));
            Assert.Equal(resultado.TotalLitros,
                resultado.Resumen.Sum(r => r.TotalLitros));
        }
        Assert.Equal(8, await prueba.Db.Ordenos.CountAsync());
    }

    [Fact]
    public async Task Produccion_sin_registros_devuelve_ceros_y_coleccion_vacia()
    {
        await using var prueba = await BasePrueba.CrearAsync();
        var ids = await PrepararProduccionHu15Async(prueba.Db);
        var servicio = new OrdenoService(prueba.Db);
        foreach (var agrupacion in new[] { "dia", "semana", "mes" })
        {
            var resultado = await servicio.ConsultarResumenAsync(
                new ConsultaProduccionDto
                {
                    ResId = ids.ResId,
                    FechaInicio = new DateTime(2026, 1, 1),
                    FechaFin = new DateTime(2026, 1, 31),
                    AgruparPor = agrupacion
                });
            Assert.Equal(0, resultado.TotalJornadas);
            Assert.Equal(0m, resultado.TotalLitros);
            Assert.Empty(resultado.Resumen);
        }
        Assert.Equal(8, await prueba.Db.Ordenos.CountAsync());
    }

    [Fact]
    public async Task Produccion_rechaza_rango_de_fechas_invertido()
    {
        await using var prueba = await BasePrueba.CrearAsync();
        var servicio = new OrdenoService(prueba.Db);
        var error = await Assert.ThrowsAsync<ArgumentException>(
            () => servicio.ConsultarResumenAsync(new ConsultaProduccionDto
            {
                FechaInicio = new DateTime(2026, 12, 31),
                FechaFin = new DateTime(2026, 12, 1)
            }));
        Assert.Contains("fecha inicial", error.Message);
    }

    [Fact]
    public async Task Produccion_rechaza_agrupacion_no_admitida()
    {
        await using var prueba = await BasePrueba.CrearAsync();
        var servicio = new OrdenoService(prueba.Db);
        var error = await Assert.ThrowsAsync<ArgumentException>(
            () => servicio.ConsultarResumenAsync(new ConsultaProduccionDto
            { AgruparPor = "anual" }));
        Assert.Contains("agrupación", error.Message);
    }

    // ==========================================
    // DATOS DE PRUEBA PARA REGISTRAR UNA RES
    // ==========================================

    private static async Task<(int Id, string Codigo)> RegistrarResEnEsquemaAnteriorAsync(LecheriaDb db)
    {
        var datos = SolicitudValida();
        await using var conexion = new SqlConnection(db.Database.GetConnectionString());
        await conexion.OpenAsync();
        await using var comando = conexion.CreateCommand();
        // El esquema previo todavía no contiene las columnas de filiación del modelo actual.
        comando.CommandText = """
            INSERT INTO dbo.Res (Codigo, Raza, Sexo, FechaNacimiento, Peso, Estado)
            OUTPUT INSERTED.Id
            VALUES (@codigo, @raza, @sexo, @nacimiento, @peso, @estado);
            """;
        comando.Parameters.AddWithValue("@codigo", datos.Codigo);
        comando.Parameters.AddWithValue("@raza", datos.Raza);
        comando.Parameters.AddWithValue("@sexo", (int)datos.Sexo);
        comando.Parameters.AddWithValue("@nacimiento", datos.FechaNacimiento.ToDateTime(TimeOnly.MinValue));
        comando.Parameters.AddWithValue("@peso", datos.Peso);
        comando.Parameters.AddWithValue("@estado", (int)datos.Estado);
        var id = (int)(await comando.ExecuteScalarAsync()
            ?? throw new InvalidOperationException("La inserción de la res anterior no devolvió su identificador."));
        return (id, datos.Codigo);
    }

    private static CrearResRequest SolicitudValida() => new()
    {
        Codigo = "RES-001",
        Raza = "Holstein",
        Sexo = Sexo.Hembra,
        FechaNacimiento =
            DateOnly.FromDateTime(DateTime.Today).AddYears(-3),
        Peso = 450.125m,
        Estado = EstadoRes.Activa
    };

    // ==========================================
    // CONFIGURACIÓN DE BASE DE DATOS TEMPORAL
    // ==========================================

    private sealed class BasePrueba(
        LecheriaDb db,
        DbContextOptions<LecheriaDb> opciones)
        : IAsyncDisposable
    {
        public LecheriaDb Db => db;

        public DbContextOptions<LecheriaDb> Opciones => opciones;

        public static async Task<BasePrueba> CrearAsync(
            bool esquemaAnterior = false,
            bool aplicarMigraciones = false,
            string? migracionObjetivo = null)
        {
            var conexion =
                Environment.GetEnvironmentVariable(
                    "Lecheria__SqlServerPruebas")
                ?? throw new InvalidOperationException(
                    "Configure Lecheria__SqlServerPruebas antes de ejecutar estas pruebas.");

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
                if (aplicarMigraciones)
                {
                    if (migracionObjetivo is null)
                    {
                        await db.Database.MigrateAsync();
                    }
                    else
                    {
                        await db.GetService<IMigrator>()
                            .MigrateAsync(migracionObjetivo);
                    }
                }
                else if (esquemaAnterior)
                {
                    await using var anterior =
                        new LecheriaDbAnterior(opciones);

                    await anterior.Database.EnsureCreatedAsync();
                }
                else
                {
                    await db.Database.EnsureCreatedAsync();
                }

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
                await db.Database.EnsureDeletedAsync();
            }
            finally
            {
                await db.DisposeAsync();
            }
        }
    }

    // ==========================================
    // CONFIGURACIÓN DEL ESQUEMA ANTERIOR
    // ==========================================

    private sealed class LecheriaDbAnterior(
        DbContextOptions<LecheriaDb> options)
        : LecheriaDb(options)
    {
        protected override void OnModelCreating(
            ModelBuilder model)
        {
            base.OnModelCreating(model);

            model.Ignore<Ordeno>();
            model.Ignore<EventoSanitario>();
            model.Ignore<Gestacion>();
            model.Ignore<ControlGestacion>();
            model.Ignore<CriaParto>();
        }
    }
}
