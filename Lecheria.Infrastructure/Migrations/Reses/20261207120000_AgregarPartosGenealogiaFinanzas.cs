using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lecheria.Infrastructure.Migrations.Reses
{
    public partial class AgregarPartosGenealogiaFinanzas : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DECLARE @bloqueoPartosFinanzas int;
                EXEC @bloqueoPartosFinanzas = sp_getapplock
                    @Resource = N'Lecheria.EsquemaPartosFinanzas',
                    @LockMode = 'Exclusive',
                    @LockOwner = 'Transaction',
                    @LockTimeout = 15000;

                IF @bloqueoPartosFinanzas < 0
                    THROW 51000, 'No se pudo bloquear la actualizacion del esquema de partos y finanzas.', 1;

                IF OBJECT_ID(N'dbo.Res', N'U') IS NULL
                    THROW 51000, 'No existe la tabla de reses para inicializar partos y genealogia.', 1;

                IF COL_LENGTH(N'dbo.Res', N'MadreId') IS NULL
                    ALTER TABLE dbo.Res ADD MadreId int NULL;
                IF COL_LENGTH(N'dbo.Res', N'PadreId') IS NULL
                    ALTER TABLE dbo.Res ADD PadreId int NULL;
                IF COL_LENGTH(N'dbo.Res', N'PartoId') IS NULL
                    ALTER TABLE dbo.Res ADD PartoId int NULL;

                IF OBJECT_ID(N'dbo.Parto', N'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.Parto (
                        Id int IDENTITY NOT NULL CONSTRAINT PK_Parto PRIMARY KEY,
                        MadreId int NOT NULL,
                        PadreId int NULL,
                        Fecha date NOT NULL,
                        CONSTRAINT FK_Parto_Res_MadreId FOREIGN KEY (MadreId) REFERENCES dbo.Res (Id),
                        CONSTRAINT FK_Parto_Res_PadreId FOREIGN KEY (PadreId) REFERENCES dbo.Res (Id)
                    );
                END;

                IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(N'dbo.Res') AND name = N'FK_Res_Res_MadreId')
                    EXEC(N'ALTER TABLE dbo.Res ADD CONSTRAINT FK_Res_Res_MadreId FOREIGN KEY (MadreId) REFERENCES dbo.Res (Id)');
                IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(N'dbo.Res') AND name = N'FK_Res_Res_PadreId')
                    EXEC(N'ALTER TABLE dbo.Res ADD CONSTRAINT FK_Res_Res_PadreId FOREIGN KEY (PadreId) REFERENCES dbo.Res (Id)');
                IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(N'dbo.Res') AND name = N'FK_Res_Parto_PartoId')
                    EXEC(N'ALTER TABLE dbo.Res ADD CONSTRAINT FK_Res_Parto_PartoId FOREIGN KEY (PartoId) REFERENCES dbo.Parto (Id)');

                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Res') AND name = N'IX_Res_MadreId')
                    EXEC(N'CREATE INDEX IX_Res_MadreId ON dbo.Res (MadreId)');
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Res') AND name = N'IX_Res_PadreId')
                    EXEC(N'CREATE INDEX IX_Res_PadreId ON dbo.Res (PadreId)');
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Res') AND name = N'IX_Res_PartoId')
                    EXEC(N'CREATE INDEX IX_Res_PartoId ON dbo.Res (PartoId)');
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Parto') AND name = N'IX_Parto_MadreId')
                    CREATE INDEX IX_Parto_MadreId ON dbo.Parto (MadreId);
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Parto') AND name = N'IX_Parto_PadreId')
                    CREATE INDEX IX_Parto_PadreId ON dbo.Parto (PadreId);

                IF OBJECT_ID(N'dbo.Venta', N'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.Venta (
                        Id int IDENTITY NOT NULL CONSTRAINT PK_Venta PRIMARY KEY,
                        Fecha datetime2 NOT NULL,
                        Producto nvarchar(max) NOT NULL,
                        Cantidad decimal(18,4) NOT NULL,
                        Importe decimal(18,4) NOT NULL
                    );
                END;

                IF OBJECT_ID(N'dbo.Costo', N'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.Costo (
                        Id int IDENTITY NOT NULL CONSTRAINT PK_Costo PRIMARY KEY,
                        Fecha datetime2 NOT NULL,
                        Concepto nvarchar(max) NOT NULL,
                        Importe decimal(18,4) NOT NULL
                    );
                END;

                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Venta') AND name = N'IX_Venta_Fecha')
                    CREATE INDEX IX_Venta_Fecha ON dbo.Venta (Fecha);
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Costo') AND name = N'IX_Costo_Fecha')
                    CREATE INDEX IX_Costo_Fecha ON dbo.Costo (Fecha);

                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(name: "FK_Res_Res_MadreId", table: "Res");
            migrationBuilder.DropForeignKey(name: "FK_Res_Res_PadreId", table: "Res");
            migrationBuilder.DropForeignKey(name: "FK_Res_Parto_PartoId", table: "Res");
            migrationBuilder.DropTable(name: "Parto", schema: "dbo");
            migrationBuilder.DropTable(name: "Venta", schema: "dbo");
            migrationBuilder.DropTable(name: "Costo", schema: "dbo");
            migrationBuilder.DropIndex(name: "IX_Res_MadreId", table: "Res");
            migrationBuilder.DropIndex(name: "IX_Res_PadreId", table: "Res");
            migrationBuilder.DropIndex(name: "IX_Res_PartoId", table: "Res");
            migrationBuilder.DropColumn(name: "MadreId", table: "Res");
            migrationBuilder.DropColumn(name: "PadreId", table: "Res");
            migrationBuilder.DropColumn(name: "PartoId", table: "Res");
        }
    }
}
