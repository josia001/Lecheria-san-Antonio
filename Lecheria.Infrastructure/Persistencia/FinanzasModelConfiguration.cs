using Lecheria.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lecheria.Infrastructure;

public static class FinanzasModelConfiguration
{
    public static void Configure(ModelBuilder model)
    {
        model.Entity<Venta>().ToTable("Venta", "dbo");
        model.Entity<Venta>().Property(venta => venta.Cantidad).HasPrecision(18, 4);
        model.Entity<Venta>().Property(venta => venta.Importe).HasPrecision(18, 4);
        model.Entity<Venta>().HasIndex(venta => venta.Fecha);

        model.Entity<Costo>().ToTable("Costo", "dbo");
        model.Entity<Costo>().Property(costo => costo.Importe).HasPrecision(18, 4);
        model.Entity<Costo>().HasIndex(costo => costo.Fecha);
    }
}
