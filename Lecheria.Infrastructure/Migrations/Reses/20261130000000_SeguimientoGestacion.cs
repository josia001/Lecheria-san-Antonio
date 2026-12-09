using Microsoft.EntityFrameworkCore.Migrations;

namespace Lecheria.Infrastructure.Migrations.Reses;

public partial class SeguimientoGestacion : Migration
{
    internal const string CrearTablas = """
        DECLARE @resultado int;
        EXEC @resultado = sp_getapplock @Resource=N'Lecheria.Reproduccion', @LockMode='Exclusive',
            @LockOwner='Transaction', @LockTimeout=15000;
        IF @resultado < 0 THROW 51001, 'No se pudo actualizar el esquema reproductivo.', 1;

        IF OBJECT_ID(N'dbo.Gestacion', N'U') IS NULL
        BEGIN
            CREATE TABLE dbo.Gestacion (
                Id int IDENTITY PRIMARY KEY, MadreId int NOT NULL REFERENCES dbo.Res(Id),
                Inicio date NOT NULL, FechaProbableParto date NOT NULL, FechaParto date NULL,
                ObservacionesParto nvarchar(max) NULL, Revision int NOT NULL);
            CREATE UNIQUE INDEX IX_Gestacion_MadreId ON dbo.Gestacion(MadreId) WHERE FechaParto IS NULL;
        END;
        IF OBJECT_ID(N'dbo.ControlGestacion', N'U') IS NULL
        BEGIN
            CREATE TABLE dbo.ControlGestacion (
                Id int IDENTITY PRIMARY KEY, GestacionId int NOT NULL REFERENCES dbo.Gestacion(Id),
                Fecha date NOT NULL, Observacion nvarchar(max) NOT NULL);
            CREATE INDEX IX_ControlGestacion_GestacionId ON dbo.ControlGestacion(GestacionId);
        END;
        IF OBJECT_ID(N'dbo.CriaParto', N'U') IS NULL
        BEGIN
            CREATE TABLE dbo.CriaParto (
                PesoNacimiento decimal(18,4) NOT NULL, ResId int PRIMARY KEY REFERENCES dbo.Res(Id), GestacionId int NOT NULL REFERENCES dbo.Gestacion(Id));
            CREATE INDEX IX_CriaParto_GestacionId ON dbo.CriaParto(GestacionId);
        END;
        """;

    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(CrearTablas);

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("CriaParto", "dbo");
        migrationBuilder.DropTable("ControlGestacion", "dbo");
        migrationBuilder.DropTable("Gestacion", "dbo");
    }
}
