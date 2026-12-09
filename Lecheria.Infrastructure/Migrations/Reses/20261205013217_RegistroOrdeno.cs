using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lecheria.Infrastructure.Migrations.Reses
{
    /// <summary>
    /// HU-14: Registrar una jornada de ordeño.
    /// </summary>
    public partial class RegistroOrdeno : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ==========================================
            // CREAR TABLA DE ORDEÑO SI NO EXISTE
            // HU-14
            // ==========================================

            migrationBuilder.Sql("""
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

                    CREATE INDEX IX_Ordenos_FechaOrdeno
                        ON dbo.Ordenos (FechaOrdeno);

                    CREATE INDEX IX_Ordenos_ResId_FechaOrdeno
                        ON dbo.Ordenos (ResId, FechaOrdeno);
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // ==========================================
            // REVERTIR MIGRACIÓN
            // PROTEGER REGISTROS DE PRODUCCIÓN
            // ==========================================

            migrationBuilder.Sql("""
                IF OBJECT_ID(N'dbo.Ordenos', N'U') IS NOT NULL
                BEGIN
                    IF EXISTS (SELECT 1 FROM dbo.Ordenos)
                    BEGIN
                        THROW 51004,
                            'No se puede eliminar la tabla Ordenos porque contiene registros de produccion.',
                            1;
                    END;

                    DROP TABLE dbo.Ordenos;
                END;
                """);
        }
    }
}