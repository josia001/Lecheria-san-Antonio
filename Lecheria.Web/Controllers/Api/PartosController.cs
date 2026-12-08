using Lecheria.Application.Dtos;
using Lecheria.Application.Exception;
using Lecheria.Application.Service;
using Lecheria.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lecheria.Web.Controllers.Api;

[ApiController]
[Authorize(Roles = "Administrador,Encargado de Ganadería")]
[Route("api/reses/{madreId:int}/partos")]
public class PartosController(PartoService partos) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(PartoResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PartoResponse>> Registrar(int madreId, RegistrarPartoRequest solicitud)
    {
        try
        {
            var parto = await partos.RegistrarAsync(madreId, solicitud);
            return CreatedAtAction(nameof(Obtener), new { madreId, id = parto.Id }, CrearRespuesta(parto));
        }
        catch (NoEncontradoException error)
        {
            return Problem(statusCode: 404, title: "Progenitor no encontrado.", detail: error.Message);
        }
        catch (AppException error)
        {
            return Problem(statusCode: 400, title: "No se pudo registrar el parto.", detail: error.Message);
        }
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(PartoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PartoResponse>> Obtener(int madreId, int id)
    {
        try
        {
            return Ok(CrearRespuesta(await partos.ObtenerAsync(madreId, id)));
        }
        catch (NoEncontradoException error)
        {
            return Problem(statusCode: 404, title: "Parto no encontrado.", detail: error.Message);
        }
    }

    private static PartoResponse CrearRespuesta(Parto parto) =>
        new(parto.Id, parto.MadreId, parto.PadreId, parto.Fecha,
            parto.Crias.OrderBy(cria => cria.Id).Select(cria => new ResResponse
            {
                Id = cria.Id, Codigo = cria.Codigo, Raza = cria.Raza, Sexo = cria.Sexo,
                FechaNacimiento = cria.FechaNacimiento, EdadAnios = cria.EdadAnios,
                Peso = cria.Peso, Estado = cria.Estado
            }).ToList());
}
