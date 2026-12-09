using System;

namespace Lecheria.Application.DTOs.Finanzas
{
    public class CostoRespuestaDto
    {
        public int Id { get; set; }

        public DateTime Fecha { get; set; }

        public string Concepto { get; set; } = string.Empty;

        public decimal Importe { get; set; }
    }
}