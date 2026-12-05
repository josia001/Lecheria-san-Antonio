namespace Lecheria.Application.DTOs.Ordeno;

/// <summary>
/// Información devuelta después de registrar
/// una jornada de ordeño.
/// HU-14.
/// </summary>
public class OrdenoRespuestaDto
{
    public int Id { get; set; }

    public int ResId { get; set; }

    public string CodigoRes { get; set; } = string.Empty;

    public DateTime FechaOrdeno { get; set; }

    public decimal CantidadLitros { get; set; }
}