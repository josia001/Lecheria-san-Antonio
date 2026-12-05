using Lecheria.Application.DTOs.Ordeno;
using Lecheria.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lecheria.Web.Controllers.Api;

/// <summary>
/// Controlador de ordeño y producción de leche.
/// HU-14: Registrar una jornada de ordeño.
/// </summary>
[ApiController]
[Route("api/producciones")]
[Authorize(Roles = "Administrador,Encargado de Ganadería")]
public class ProduccionesController : ControllerBase
{
    private readonly IOrdenoService _ordenoService;

    public ProduccionesController(
        IOrdenoService ordenoService)
    {
        _ordenoService = ordenoService;
    }

    // ==========================================
    // REGISTRAR JORNADA DE ORDEÑO
    // HU-14
    // POST /api/producciones
    // ==========================================

    [HttpPost]
    [ProducesResponseType(
        typeof(OrdenoRespuestaDto),
        StatusCodes.Status201Created)]
    [ProducesResponseType(
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(
        StatusCodes.Status403Forbidden)]
    [ProducesResponseType(
        StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Registrar(
        [FromBody] RegistrarOrdenoDto dto)
    {
        try
        {
            var resultado =
                await _ordenoService.RegistrarAsync(dto);

            return StatusCode(
                StatusCodes.Status201Created,
                resultado);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new
            {
                mensaje = ex.Message
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new
            {
                mensaje = ex.Message
            });
        }
    }
}