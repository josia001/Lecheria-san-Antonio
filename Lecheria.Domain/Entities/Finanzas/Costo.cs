namespace Lecheria.Domain.Entities;

public class Costo : EntityBase
{
    public DateTime Fecha { get; set; }
    public string Concepto { get; set; } = string.Empty;
    public decimal Importe { get; set; }
}
