using System;
using System.Collections.Generic;

namespace Lecheria.Application.DTOs.Ordeno
{
    public class ResumenProduccionDto
    {
        public int? ResId { get; set; }

        public DateTime? FechaInicio { get; set; }

        public DateTime? FechaFin { get; set; }

        public string AgruparPor { get; set; } = "dia";

        public int TotalJornadas { get; set; }

        public decimal TotalLitros { get; set; }

        public List<PeriodoProduccionDto> Resumen { get; set; }
            = new List<PeriodoProduccionDto>();
    }
}