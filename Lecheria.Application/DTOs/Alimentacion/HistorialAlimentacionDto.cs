namespace Lecheria.Application.DTOs.Alimentacion;

/// <summary>
/// Representa un registro del historial de alimentación
/// suministrada a una res (HU-07).
/// </summary>
public class HistorialAlimentacionDto
{
    public int Id { get; set; }

    public int ResId { get; set; }

    public string TipoAlimento { get; set; } = string.Empty;

    public decimal Cantidad { get; set; }

    public string UnidadMedida { get; set; } = string.Empty;

    public DateTime FechaSuministro { get; set; }
}