using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Lecheria.Application.DTOs.Finanzas;
using Lecheria.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lecheria.Web.Controllers.Api;

/// <summary>
/// Controlador de costos de producción.
/// HU-17: Registrar y consultar costos de producción.
/// </summary>
[ApiController]
[Route("api/costos")]
[Authorize(Roles = "Administrador")]
public class CostosController : ControllerBase
{
    private readonly ICostoService _costoService;

    public CostosController(ICostoService costoService)
    {
        _costoService = costoService;
    }

    // ==========================================
    // HU-17: REGISTRAR COSTO DE PRODUCCIÓN
    // POST /api/costos
    // ==========================================

    [HttpPost]
    [ProducesResponseType(
        typeof(CostoRespuestaDto),
        StatusCodes.Status201Created)]
    [ProducesResponseType(
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(
        StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Registrar(
        [FromBody] RegistrarCostoDto dto)
    {
        try
        {
            var resultado =
                await _costoService.RegistrarAsync(dto);

            return StatusCode(
                StatusCodes.Status201Created,
                resultado);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new
            {
                mensaje = ex.Message
            });
        }
    }

    // ==========================================
    // HU-17: CONSULTAR COSTOS DE PRODUCCIÓN
    // GET /api/costos
    // ==========================================

    [HttpGet]
    [ProducesResponseType(
        typeof(List<CostoRespuestaDto>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(
        StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Consultar(
        [FromQuery] DateTime? fechaInicio = null,
        [FromQuery] DateTime? fechaFin = null)
    {
        try
        {
            var resultado =
                await _costoService.ConsultarAsync(
                    fechaInicio,
                    fechaFin);

            return Ok(resultado);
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