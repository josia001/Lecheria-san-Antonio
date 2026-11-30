namespace Lecheria.Domain.Entities;

public class Gestacion : EntityBase
{
    public int MadreId { get; set; }
    public DateOnly Inicio { get; set; }
    public DateOnly FechaProbableParto { get; set; }
    public DateOnly? FechaParto { get; set; }
    public string? ObservacionesParto { get; set; }
    public int Revision { get; set; }
    public List<ControlGestacion> Controles { get; set; } = new();
    public List<CriaParto> Crias { get; set; } = new();
}

public class ControlGestacion : EntityBase
{
    public int GestacionId { get; set; }
    public DateOnly Fecha { get; set; }
    public string Observacion { get; set; } = string.Empty;
}

public class CriaParto
{
    public int GestacionId { get; set; }
    public int ResId { get; set; }
    public decimal PesoNacimiento { get; set; }
    public Res Res { get; set; } = null!;
}
