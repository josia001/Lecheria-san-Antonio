using System.ComponentModel.DataAnnotations;

namespace Lecheria.Application.DTOs.Ordeno;

/// <summary>
/// Datos necesarios para registrar una jornada de ordeño.
/// HU-14.
/// </summary>
public class RegistrarOrdenoDto
{
    [Range(1, int.MaxValue,
        ErrorMessage = "Debe seleccionar una res válida.")]
    public int ResId { get; set; }

    [Required(ErrorMessage = "La fecha y hora del ordeño son obligatorias.")]
    public DateTime? FechaOrdeno { get; set; }

    [Range(typeof(decimal), "0.0001", "99999999999999.9999",
        ErrorMessage = "La cantidad de leche debe ser mayor que cero y estar dentro del rango permitido.")]
    public decimal CantidadLitros { get; set; }
}