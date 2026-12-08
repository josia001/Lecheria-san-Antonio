using Lecheria.Domain.Enums;

namespace Lecheria.Application.Dtos;

public sealed class RegistrarPartoRequest
{
    public DateOnly Fecha { get; set; }
    public int? PadreId { get; set; }
    public List<RegistrarCriaRequest?> Crias { get; set; } = new();
}

public sealed class RegistrarCriaRequest
{
    public string Codigo { get; set; } = string.Empty;
    public string Raza { get; set; } = string.Empty;
    public Sexo Sexo { get; set; }
    public decimal Peso { get; set; }
}

public sealed record PartoResponse(
    int Id, int MadreId, int? PadreId, DateOnly Fecha, IReadOnlyList<ResResponse> Crias);
