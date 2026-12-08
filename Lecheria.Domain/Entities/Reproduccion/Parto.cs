namespace Lecheria.Domain.Entities;

public class Parto : EntityBase
{
    public int MadreId { get; set; }
    public int? PadreId { get; set; }
    public DateOnly Fecha { get; set; }
    public ICollection<Res> Crias { get; set; } = new List<Res>();
}
