using Lecheria.Application.Dtos;
using Lecheria.Application.DTOs.Finanzas;
using Lecheria.Application.Exception;
using Lecheria.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lecheria.Web.Controllers.Api;

[ApiController]
[Authorize(Policy = "SoloAdministrador")]
[Route("api/reportes")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public class ReportesController(
    IResumenFinancieroService resumen,
    IReporteProduccionVentasService reporteProduccionVentas)
    : ControllerBase
{
    // Endpoint existente: resumen financiero.
    [HttpGet("resumen-financiero")]
    [ProducesResponseType(typeof(ResumenFinancieroResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails),
        StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ResumenFinancieroResponse>> ConsultarResumen(
        [FromQuery] DateOnly? desde,
        [FromQuery] DateOnly? hasta)
    {
        try
        {
            return Ok(await resumen.ConsultarAsync(
                desde.GetValueOrDefault(),
                hasta.GetValueOrDefault()));
        }
        catch (AppException error)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "No se pudo consultar el resumen financiero.",
                detail: error.Message);
        }
    }

    // HU-20: Reporte de producción de leche y ventas por período.
    [HttpGet("produccion-ventas")]
    [ProducesResponseType(typeof(ReporteProduccionVentasDto),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails),
        StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ReporteProduccionVentasDto>>
        ConsultarProduccionVentas(
            [FromQuery] DateOnly? fechaInicio,
            [FromQuery] DateOnly? fechaFin)
    {
        try
        {
            var reporte = await reporteProduccionVentas.ConsultarAsync(
                fechaInicio.GetValueOrDefault(),
                fechaFin.GetValueOrDefault());

            return Ok(reporte);
        }
        catch (AppException error)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "No se pudo consultar el reporte de producción y ventas.",
                detail: error.Message);
        }
    }
}