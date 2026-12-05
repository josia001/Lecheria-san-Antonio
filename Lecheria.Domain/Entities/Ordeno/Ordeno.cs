namespace Lecheria.Domain.Entities;

/// <summary>
/// Representa una jornada de ordeño asociada a una res.
/// HU-14: Registrar una jornada de ordeño.
/// </summary>
public class Ordeno : EntityBase
{
    // Identificador de la vaca.
    public int ResId { get; set; }

    // Relación con la entidad Res.
    public Res Res { get; set; } = null!;

    // Fecha y hora de la jornada de ordeño.
    public DateTime FechaOrdeno { get; set; }

    // Cantidad de leche producida en litros.
    public decimal CantidadLitros { get; set; }
}