namespace Lecheria.Application.DTOs.Ordeno
{
    public class PeriodoProduccionDto
    {
        public string Periodo { get; set; } = string.Empty;

        public int TotalJornadas { get; set; }

        public decimal TotalLitros { get; set; }
    }
}