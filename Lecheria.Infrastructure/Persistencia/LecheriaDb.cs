using Lecheria.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lecheria.Infrastructure;

public class LecheriaDb(DbContextOptions<LecheriaDb> options)
    : DbContext(options)
{
    public DbSet<Alimentacion> Alimentaciones => Set<Alimentacion>();

    protected override void OnModelCreating(ModelBuilder model)
    {
<<<<<<< HEAD
        model.Entity<Res>().HasIndex(r => r.Codigo).IsUnique();
        model.Entity<Res>().Property(r => r.Codigo).HasMaxLength(Res.LongitudMaximaCodigo).UseCollation("Latin1_General_100_CI_AS");
        model.Entity<Res>().Property(r => r.Peso).HasPrecision(18, 4);

        model.Entity<EventoSanitario>().ToTable("EventoSanitario", "dbo");
=======
        base.OnModelCreating(model);

        // ==========================================
        // CONFIGURACI覰 DE RESES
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
        // CONFIGURACI覰 DE ALIMENTACI覰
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
        // CONFIGURACI覰 DE EVENTOS SANITARIOS
        // HU-08
        // ==========================================

        model.Entity<EventoSanitario>()
            .ToTable("EventoSanitario", "dbo");

>>>>>>> fix: agregar inicializaci贸n compatible de alimentaci贸n
        model.Entity<EventoSanitario>()
            .HasOne<Res>()
            .WithMany()
            .HasForeignKey(evento => evento.ResId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    // ==========================================
    // INICIALIZACI覰 DE LA BASE DE DATOS GANADERA
    // COMPATIBILIDAD CON ENSURECREATED
    // ==========================================

    public async Task InicializarAsync()
    {
        // Crea la base de datos y sus tablas cuando corresponde.
        // No actualiza el esquema de una base que ya contiene tablas.

        await Database.EnsureCreatedAsync();

<<<<<<< HEAD
        // EnsureCreated no agrega tablas a las bases de ganado que ya existen.
        await using var transaccion = await Database.BeginTransactionAsync();
=======
        // Ambas comprobaciones se ejecutan en una transacci髇.

        await using var transaccion =
            await Database.BeginTransactionAsync();

        // ==========================================
        // VERIFICAR TABLA DE RESES
        // ==========================================

>>>>>>> fix: agregar inicializaci贸n compatible de alimentaci贸n
        await Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'dbo.Res', N'U') IS NULL
            BEGIN
                THROW 51002,
                    'No existe dbo.Res. Revise la inicializacion de la base de datos ganadera.',
                    1;
            END;
            """);
<<<<<<< HEAD
=======

        // ==========================================
        // INICIALIZACI覰 DEL ESQUEMA SANITARIO
        // HU-08 - JOS虯S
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
        // INICIALIZACI覰 DEL ESQUEMA DE ALIMENTACI覰
        // HU-06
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
        // CONFIRMAR TRANSACCI覰
        // ==========================================

>>>>>>> fix: agregar inicializaci贸n compatible de alimentaci贸n
        await transaccion.CommitAsync();
    }
}