namespace Lecheria.Domain.Entities;

public class Venta : EntityBase
{
    public DateTime Fecha { get; set; }
    public string Producto { get; set; } = string.Empty;
    public decimal Cantidad { get; set; }
    public decimal Importe { get; set; }
}
