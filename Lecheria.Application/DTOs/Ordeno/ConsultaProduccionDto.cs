using System;
using System.ComponentModel.DataAnnotations;

namespace Lecheria.Application.DTOs.Ordeno
{
    public class ConsultaProduccionDto
    {
        [Range(1, int.MaxValue)]
        public int? ResId { get; set; }

        public DateTime? FechaInicio { get; set; }

        public DateTime? FechaFin { get; set; }

        public string AgruparPor { get; set; } = "dia";
    }
}