using Lecheria.Application.Dtos;
using Lecheria.Application.Exception;
using Lecheria.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lecheria.Web.Controllers.Api;

[ApiController]
[Authorize(Roles = "Administrador,Encargado de Ganadería,Veterinario")]
[Route("api/reses/{id:int}/genealogia")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public class GenealogiaController(IGenealogiaService genealogia) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(GenealogiaResResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GenealogiaResResponse>> Obtener(int id)
    {
        try
        {
            return Ok(await genealogia.ObtenerAsync(id));
        }
        catch (NoEncontradoException error)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound,
                title: "Res no encontrada.", detail: error.Message);
        }
    }
}
