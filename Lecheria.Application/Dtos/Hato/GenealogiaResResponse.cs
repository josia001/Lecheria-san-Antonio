using Lecheria.Domain.Enums;

namespace Lecheria.Application.Dtos;

public sealed record ResGenealogicaResponse(
    int Id, string Codigo, Sexo Sexo, DateOnly FechaNacimiento);

public sealed record GenealogiaResResponse(
    ResGenealogicaResponse Res,
    ResGenealogicaResponse? Madre,
    ResGenealogicaResponse? Padre,
    IReadOnlyList<ResGenealogicaResponse> Descendientes,
    IReadOnlyList<string> Avisos);
