using System;
using System.ComponentModel.DataAnnotations;

namespace Lecheria.Application.DTOs.Finanzas
{
    public class RegistrarCostoDto
    {
        [Required(ErrorMessage = "La fecha del costo es obligatoria.")]
        public DateTime? Fecha { get; set; }

        [Required(ErrorMessage = "El concepto del costo es obligatorio.")]
        public string Concepto { get; set; } = string.Empty;

        [Required(ErrorMessage = "El importe es obligatorio.")]
        [Range(typeof(decimal), "0", "99999999999999.9999",
            ErrorMessage = "El importe debe ser válido y no negativo.")]
        public decimal? Importe { get; set; }
    }
}