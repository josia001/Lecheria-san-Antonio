using Lecheria.Domain.Enums;

namespace Lecheria.Application.Dtos;

public record IniciarGestacion(int MadreId, DateOnly Inicio, DateOnly FechaProbableParto);
public record RegistrarControl(DateOnly Fecha, string Observacion);
public record DatosCria(string Codigo, string Raza, Sexo Sexo, decimal Peso);
public record RegistrarParto(DateOnly Fecha, string? Observaciones, List<DatosCria> Crias);

public record FichaCria(int ResId, string Codigo, string Raza, Sexo Sexo, decimal PesoNacimiento);
public record FichaGestacion(int Id, int MadreId, DateOnly Inicio, DateOnly FechaProbableParto,
    string Estado, DateOnly? FechaParto, string? ObservacionesParto,
    List<RegistrarControl> Controles, List<FichaCria> Crias);
