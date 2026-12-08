namespace Lecheria.Application.Dtos;

public sealed record ResumenFinancieroResponse(
    DateOnly Desde,
    DateOnly Hasta,
    decimal TotalVentas,
    decimal TotalCostos,
    decimal Resultado,
    int CantidadVentas,
    int CantidadCostos)
{
    public bool HayMovimientos => CantidadVentas > 0 || CantidadCostos > 0;
    public string? Mensaje => HayMovimientos ? null : "No existen movimientos en el período seleccionado.";
}
