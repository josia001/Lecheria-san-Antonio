using Lecheria.Application.Dtos;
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
public class ReportesController(IResumenFinancieroService resumen) : ControllerBase
{
    [HttpGet("resumen-financiero")]
    [ProducesResponseType(typeof(ResumenFinancieroResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ResumenFinancieroResponse>> ConsultarResumen(
        [FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta)
    {
        try
        {
            return Ok(await resumen.ConsultarAsync(desde.GetValueOrDefault(), hasta.GetValueOrDefault()));
        }
        catch (AppException error)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest,
                title: "No se pudo consultar el resumen financiero.", detail: error.Message);
        }
    }
}
