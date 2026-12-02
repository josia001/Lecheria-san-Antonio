using Lecheria.Application.Dtos;
using Lecheria.Application.Exception;
using Lecheria.Application.Service;
using Microsoft.AspNetCore.Mvc;

namespace Lecheria.Web.Controllers.Api;

[ApiController]
[Route("api/gestaciones")]
public class GestacionesController(GestacionService servicio) : ControllerBase
{
    [HttpPost]
    public Task<ActionResult<FichaGestacion>> Iniciar(IniciarGestacion datos) =>
        Ejecutar(async () => { var ficha = await servicio.IniciarAsync(datos);
            return CreatedAtAction(nameof(Obtener), new { id = ficha.Id }, ficha); });

    [HttpGet("{id:int}")]
    public Task<ActionResult<FichaGestacion>> Obtener(int id) =>
        Ejecutar(async () => Ok(await servicio.ObtenerAsync(id)));

    [HttpGet("~/api/reses/{madreId:int}/gestaciones")]
    public async Task<ActionResult<List<FichaGestacion>>> Historial(int madreId)
    {
        try { return Ok(await servicio.HistorialAsync(madreId)); }
        catch (NoEncontradoException e) { return Problem(statusCode: 404, detail: e.Message); }
    }

    [HttpPost("{id:int}/controles")]
    public Task<ActionResult<FichaGestacion>> Control(int id, RegistrarControl datos) =>
        Ejecutar(async () => Ok(await servicio.ControlAsync(id, datos)));

    [HttpPost("{id:int}/parto")]
    public Task<ActionResult<FichaGestacion>> Parto(int id, RegistrarParto datos) =>
        Ejecutar(async () => Ok(await servicio.PartoAsync(id, datos)));

    private async Task<ActionResult<FichaGestacion>> Ejecutar(Func<Task<ActionResult<FichaGestacion>>> accion)
    {
        try { return await accion(); }
        catch (NoEncontradoException e) { return Problem(statusCode: 404, detail: e.Message); }
        catch (AppException e) { return Problem(statusCode: 400, detail: e.Message); }
    }
}
