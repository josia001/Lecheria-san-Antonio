using Lecheria.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lecheria.Infrastructure;

public class LecheriaDb(DbContextOptions<LecheriaDb> options)
    : DbContext(options)
{
    // ==========================================
    // CONJUNTOS DE ENTIDADES
    // ==========================================

    public DbSet<Alimentacion> Alimentaciones => Set<Alimentacion>();

    public DbSet<Ordeno> Ordenos => Set<Ordeno>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        // ==========================================
        // CONFIGURACIÓN DE RESES
        // HU-03, HU-04 Y HU-05
        // ==========================================

        model.Entity<Res>()
            .HasIndex(r => r.Codigo)
            .IsUnique();

        model.Entity<Res>()
            .Property(r => r.Codigo)
            .HasMaxLength(Res.LongitudMaximaCodigo)
            .UseCollation("Latin1_General_100_CI_AS");

        model.Entity<Res>()
            .Property(r => r.Peso)
            .HasPrecision(18, 4);

        // ==========================================
        // CONFIGURACIÓN DE EVENTOS SANITARIOS
        // HU-08
        // ==========================================

        model.Entity<Res>()
            .HasOne<Res>()
            .WithMany()
            .HasForeignKey(res => res.MadreId)
            .OnDelete(DeleteBehavior.Restrict);

        model.Entity<Res>()
            .HasOne<Res>()
            .WithMany()
            .HasForeignKey(res => res.PadreId)
            .OnDelete(DeleteBehavior.Restrict);

        var parto = model.Entity<Parto>();
        parto.ToTable("Parto", "dbo");
        parto.HasOne<Res>().WithMany()
            .HasForeignKey(registro => registro.MadreId)
            .OnDelete(DeleteBehavior.Restrict);
        parto.HasOne<Res>().WithMany()
            .HasForeignKey(registro => registro.PadreId)
            .OnDelete(DeleteBehavior.Restrict);
        parto.HasMany(registro => registro.Crias).WithOne()
            .HasForeignKey(res => res.PartoId)
            .OnDelete(DeleteBehavior.Restrict);

        FinanzasModelConfiguration.Configure(model);

        model.Entity<EventoSanitario>()
            .ToTable("EventoSanitario", "dbo");

        model.Entity<EventoSanitario>()
            .HasOne<Res>()
            .WithMany()
            .HasForeignKey(evento => evento.ResId)
            .OnDelete(DeleteBehavior.Restrict);

        // ==========================================
        // CONFIGURACIÓN DE ALIMENTACIÓN
        // HU-06 Y HU-07
        // ==========================================

        model.Entity<Alimentacion>(entity =>
        {
            entity.ToTable("Alimentaciones", "dbo");

            entity.HasKey(a => a.Id);

            entity.Property(a => a.TipoAlimento)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(a => a.Cantidad)
                .HasPrecision(18, 4)
                .IsRequired();

            entity.Property(a => a.UnidadMedida)
                .IsRequired()
                .HasMaxLength(30);

            entity.Property(a => a.FechaSuministro)
                .IsRequired();

            entity.HasOne(a => a.Res)
                .WithMany()
                .HasForeignKey(a => a.ResId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ==========================================
        // CONFIGURACIÓN DE ORDEÑO
        // HU-14 - REGISTRAR JORNADA DE ORDEÑO
        // ==========================================

        model.Entity<Ordeno>(entity =>
        {
            entity.ToTable("Ordenos", "dbo", tabla =>
            {
                tabla.HasCheckConstraint(
                    "CK_Ordenos_CantidadLitros",
                    "[CantidadLitros] > 0");
            });

            entity.HasKey(o => o.Id);

            entity.Property(o => o.FechaOrdeno)
                .IsRequired();

            entity.Property(o => o.CantidadLitros)
                .HasPrecision(18, 4)
                .IsRequired();

            entity.HasOne(o => o.Res)
                .WithMany()
                .HasForeignKey(o => o.ResId)
                .OnDelete(DeleteBehavior.Restrict);

            // Facilita las consultas por res y fecha.
            entity.HasIndex(o => new
            {
                o.ResId,
                o.FechaOrdeno
            });

            // Facilita las consultas por período.
            entity.HasIndex(o => o.FechaOrdeno);
        });

        // ==========================================
        // CONFIGURACIÓN DE GESTACIÓN
        // HU-11 - JOSÍAS
        // ==========================================

        var gestacion = model.Entity<Gestacion>();

        gestacion.ToTable("Gestacion", "dbo");

        gestacion.HasOne<Res>()
            .WithMany()
            .HasForeignKey(g => g.MadreId)
            .OnDelete(DeleteBehavior.Restrict);

        gestacion.HasIndex(g => g.MadreId)
            .IsUnique()
            .HasFilter("[FechaParto] IS NULL");

        gestacion.Property(g => g.Revision)
            .IsConcurrencyToken();

        gestacion.HasMany(g => g.Controles)
            .WithOne()
            .HasForeignKey(c => c.GestacionId)
            .OnDelete(DeleteBehavior.Restrict);

        gestacion.HasMany(g => g.Crias)
            .WithOne()
            .HasForeignKey(c => c.GestacionId)
            .OnDelete(DeleteBehavior.Restrict);

        model.Entity<ControlGestacion>()
            .ToTable("ControlGestacion", "dbo");

        // ==========================================
        // CONFIGURACIÓN DE PARTO Y CRÍAS
        // HU-12
        // ==========================================

        var cria = model.Entity<CriaParto>();

        cria.ToTable("CriaParto", "dbo");

        cria.Property(c => c.PesoNacimiento)
            .HasPrecision(18, 4);

        cria.HasKey(c => c.ResId);

        cria.Property(c => c.ResId)
            .ValueGeneratedNever();

        cria.HasOne(c => c.Res)
            .WithMany()
            .HasForeignKey(c => c.ResId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    // ==========================================
    // INICIALIZACIÓN DE LA BASE DE DATOS GANADERA
    // ==========================================

    public async Task InicializarAsync()
    {
        await Database.EnsureCreatedAsync();

        await using var transaccion =
            await Database.BeginTransactionAsync();

        // ==========================================
        // VERIFICAR TABLA DE RESES
        // ==========================================

        await Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'dbo.Res', N'U') IS NULL
            BEGIN
                THROW 51002,
                    'No existe dbo.Res. Revise la inicializacion de la base de datos ganadera.',
                    1;
            END;
            """);

        // ==========================================
        // INICIALIZACIÓN DEL ESQUEMA SANITARIO
        // HU-08
        // ==========================================

        await Database.ExecuteSqlRawAsync("""
            DECLARE @bloqueoSanitario int;

            EXEC @bloqueoSanitario = sp_getapplock
                @Resource = N'Lecheria.EsquemaSanitario',
                @LockMode = 'Exclusive',
                @LockOwner = 'Transaction',
                @LockTimeout = 15000;

            IF @bloqueoSanitario < 0
            BEGIN
                THROW 51000,
                    'No se pudo bloquear la actualizacion del esquema sanitario.',
                    1;
            END;

            IF OBJECT_ID(N'dbo.EventoSanitario', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.EventoSanitario
                (
                    Id int IDENTITY(1,1) NOT NULL,

                    ResId int NOT NULL,

                    Tipo int NOT NULL,

                    Fecha datetime2 NOT NULL,

                    Descripcion nvarchar(max) NOT NULL,

                    CONSTRAINT PK_EventoSanitario
                        PRIMARY KEY (Id),

                    CONSTRAINT FK_EventoSanitario_Res_ResId
                        FOREIGN KEY (ResId)
                        REFERENCES dbo.Res (Id)
                );

                CREATE INDEX IX_EventoSanitario_ResId
                    ON dbo.EventoSanitario (ResId);
            END;
            """);

        // ==========================================
        // INICIALIZACIÓN DEL ESQUEMA DE ALIMENTACIÓN
        // HU-06 Y HU-07
        // ==========================================

        await Database.ExecuteSqlRawAsync("""
            DECLARE @bloqueoAlimentacion int;

            EXEC @bloqueoAlimentacion = sp_getapplock
                @Resource = N'Lecheria.EsquemaAlimentacion',
                @LockMode = 'Exclusive',
                @LockOwner = 'Transaction',
                @LockTimeout = 15000;

            IF @bloqueoAlimentacion < 0
            BEGIN
                THROW 51001,
                    'No se pudo bloquear la actualizacion del esquema de alimentacion.',
                    1;
            END;

            IF OBJECT_ID(N'dbo.Alimentaciones', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.Alimentaciones
                (
                    Id int IDENTITY(1,1) NOT NULL,

                    ResId int NOT NULL,

                    TipoAlimento nvarchar(100) NOT NULL,

                    Cantidad decimal(18,4) NOT NULL,

                    UnidadMedida nvarchar(30) NOT NULL,

                    FechaSuministro datetime2 NOT NULL,

                    CONSTRAINT PK_Alimentaciones
                        PRIMARY KEY (Id),

                    CONSTRAINT FK_Alimentaciones_Res_ResId
                        FOREIGN KEY (ResId)
                        REFERENCES dbo.Res (Id)
                );

                CREATE INDEX IX_Alimentaciones_ResId
                    ON dbo.Alimentaciones (ResId);
            END;
            """);

        // ==========================================
        // INICIALIZACIÓN DEL ESQUEMA DE ORDEÑO
        // HU-14 - REGISTRAR JORNADA DE ORDEÑO
        // ==========================================

        await Database.ExecuteSqlRawAsync("""
            DECLARE @bloqueoOrdeno int;

            EXEC @bloqueoOrdeno = sp_getapplock
                @Resource = N'Lecheria.EsquemaOrdeno',
                @LockMode = 'Exclusive',
                @LockOwner = 'Transaction',
                @LockTimeout = 15000;

            IF @bloqueoOrdeno < 0
            BEGIN
                THROW 51003,
                    'No se pudo bloquear la actualizacion del esquema de ordeno.',
                    1;
            END;

            IF OBJECT_ID(N'dbo.Ordenos', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.Ordenos
                (
                    Id int IDENTITY(1,1) NOT NULL,

                    ResId int NOT NULL,

                    FechaOrdeno datetime2 NOT NULL,

                    CantidadLitros decimal(18,4) NOT NULL,

                    CONSTRAINT PK_Ordenos
                        PRIMARY KEY (Id),

                    CONSTRAINT FK_Ordenos_Res_ResId
                        FOREIGN KEY (ResId)
                        REFERENCES dbo.Res (Id),

                    CONSTRAINT CK_Ordenos_CantidadLitros
                        CHECK (CantidadLitros > 0)
                );

                CREATE INDEX IX_Ordenos_ResId_FechaOrdeno
                    ON dbo.Ordenos (ResId, FechaOrdeno);

                CREATE INDEX IX_Ordenos_FechaOrdeno
                    ON dbo.Ordenos (FechaOrdeno);
            END;
            """);

        // ==========================================
        // INICIALIZACIÓN DEL ESQUEMA DE GESTACIÓN
        // HU-11 Y HU-12
        // ==========================================

        await Database.ExecuteSqlRawAsync(
            Migrations.Reses.SeguimientoGestacion.CrearTablas);

        // ==========================================
        // CONFIRMAR TRANSACCIÓN
        // ==========================================

        await Database.ExecuteSqlRawAsync(EsquemaPartosFinanzas.Sql);

        await transaccion.CommitAsync();
    }
}