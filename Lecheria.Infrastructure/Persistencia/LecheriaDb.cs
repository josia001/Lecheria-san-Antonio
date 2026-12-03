using Lecheria.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lecheria.Infrastructure;

public class LecheriaDb(DbContextOptions<LecheriaDb> options)
    : DbContext(options)
{
    public DbSet<Alimentacion> Alimentaciones => Set<Alimentacion>();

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

        model.Entity<EventoSanitario>()
            .ToTable("EventoSanitario", "dbo");

        model.Entity<EventoSanitario>()
            .HasOne<Res>()
            .WithMany()
            .HasForeignKey(evento => evento.ResId)
            .OnDelete(DeleteBehavior.Restrict);

        // ==========================================
        // CONFIGURACIÓN DE ALIMENTACIÓN
        // HU-06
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
 

        await Database.ExecuteSqlRawAsync(
            Migrations.Reses.SeguimientoGestacion.CrearTablas);

        await transaccion.CommitAsync();
    }
}