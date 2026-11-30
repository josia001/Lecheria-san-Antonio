using Lecheria.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lecheria.Infrastructure;

public class LecheriaDb(DbContextOptions<LecheriaDb> options)
    : DbContext(options)
{
    public DbSet<Alimentacion> Alimentaciones => Set<Alimentacion>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        var gestacion = model.Entity<Gestacion>();
        gestacion.ToTable("Gestacion", "dbo");
        gestacion.HasOne<Res>().WithMany().HasForeignKey(g => g.MadreId).OnDelete(DeleteBehavior.Restrict);
        gestacion.HasIndex(g => g.MadreId).IsUnique().HasFilter("[FechaParto] IS NULL");
        gestacion.Property(g => g.Revision).IsConcurrencyToken();
        gestacion.HasMany(g => g.Controles).WithOne().HasForeignKey(c => c.GestacionId).OnDelete(DeleteBehavior.Restrict);
        gestacion.HasMany(g => g.Crias).WithOne().HasForeignKey(c => c.GestacionId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<ControlGestacion>().ToTable("ControlGestacion", "dbo");
        var cria = model.Entity<CriaParto>();
        cria.ToTable("CriaParto", "dbo");
        cria.Property(c => c.PesoNacimiento).HasPrecision(18, 4);
        cria.HasKey(c => c.ResId);
        cria.Property(c => c.ResId).ValueGeneratedNever();
        cria.HasOne(c => c.Res).WithMany().HasForeignKey(c => c.ResId).OnDelete(DeleteBehavior.Restrict);

        var alimento = model.Entity<Alimentacion>();
        alimento.Property(a => a.TipoAlimento).HasMaxLength(100);
        alimento.Property(a => a.UnidadMedida).HasMaxLength(30);
        alimento.Property(a => a.Cantidad).HasPrecision(18, 4);
        alimento.HasOne(a => a.Res).WithMany().HasForeignKey(a => a.ResId).OnDelete(DeleteBehavior.Restrict);

        model.Entity<Res>().HasIndex(r => r.Codigo).IsUnique();
        model.Entity<Res>().Property(r => r.Codigo).HasMaxLength(Res.LongitudMaximaCodigo).UseCollation("Latin1_General_100_CI_AS");
        model.Entity<Res>().Property(r => r.Peso).HasPrecision(18, 4);

        model.Entity<EventoSanitario>().ToTable("EventoSanitario", "dbo");
        model.Entity<EventoSanitario>()
            .HasOne<Res>()
            .WithMany()
            .HasForeignKey(evento => evento.ResId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    public async Task InicializarAsync()
    {
        await Database.EnsureCreatedAsync();

        // EnsureCreated no agrega tablas a las bases de ganado que ya existen.
        await using var transaccion = await Database.BeginTransactionAsync();
        await Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'dbo.EventoSanitario', N'U') IS NULL
            BEGIN
                DECLARE @bloqueo int;
                EXEC @bloqueo = sp_getapplock
                    @Resource = N'Lecheria.EsquemaSanitario',
                    @LockMode = 'Exclusive',
                    @LockOwner = 'Transaction',
                    @LockTimeout = 15000;

                IF @bloqueo < 0
                    THROW 51000, 'No se pudo bloquear la actualizacion del esquema sanitario.', 1;

                IF OBJECT_ID(N'dbo.EventoSanitario', N'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.EventoSanitario (
                        Id int IDENTITY NOT NULL CONSTRAINT PK_EventoSanitario PRIMARY KEY,
                        ResId int NOT NULL,
                        Tipo int NOT NULL,
                        Fecha datetime2 NOT NULL,
                        Descripcion nvarchar(max) NOT NULL,
                        CONSTRAINT FK_EventoSanitario_Res_ResId
                            FOREIGN KEY (ResId) REFERENCES dbo.Res (Id)
                    );

                    CREATE INDEX IX_EventoSanitario_ResId ON dbo.EventoSanitario (ResId);
                END;
            END;
            """);
        await Database.ExecuteSqlRawAsync(Migrations.Reses.SeguimientoGestacion.CrearTablas);
        await transaccion.CommitAsync();
    }
}