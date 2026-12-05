using Lecheria.Application.DTOs.Ordeno;
using Lecheria.Application.Interfaces;
using Lecheria.Domain.Entities;
using Lecheria.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Lecheria.Infrastructure.Services;

/// <summary>
/// Servicio de registro de jornadas de ordeño.
/// HU-14: Registrar una jornada de ordeño.
/// </summary>
public class OrdenoService : IOrdenoService
{
    private readonly LecheriaDb _context;

    public OrdenoService(LecheriaDb context)
    {
        _context = context;
    }

    // ==========================================
    // REGISTRAR JORNADA DE ORDEÑO
    // HU-14
    // ==========================================

    public async Task<OrdenoRespuestaDto> RegistrarAsync(
        RegistrarOrdenoDto dto)
    {
        // ==========================================
        // VALIDAR IDENTIFICADOR DE LA RES
        // ==========================================

        if (dto.ResId <= 0)
        {
            throw new ArgumentException(
                "Debe seleccionar una res válida.");
        }

        // ==========================================
        // VERIFICAR QUE LA RES EXISTA
        // ==========================================

        var res = await _context.Set<Res>()
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == dto.ResId);

        if (res == null)
        {
            throw new KeyNotFoundException(
                "La res indicada no existe.");
        }

        // ==========================================
        // VALIDAR QUE LA RES SEA HEMBRA
        // ==========================================

        if (res.Sexo != Sexo.Hembra)
        {
            throw new ArgumentException(
                "Solo se puede registrar producción de leche de una vaca.");
        }

        // ==========================================
        // VALIDAR FECHA Y HORA DEL ORDEÑO
        // ==========================================

        if (!dto.FechaOrdeno.HasValue ||
            dto.FechaOrdeno.Value == default)
        {
            throw new ArgumentException(
                "La fecha y hora del ordeño son obligatorias.");
        }

        // ==========================================
        // VALIDAR CANTIDAD DE LECHE
        // ==========================================

        if (dto.CantidadLitros <= 0)
        {
            throw new ArgumentException(
                "La cantidad de leche debe ser mayor que cero.");
        }

        if (dto.CantidadLitros > 99999999999999.9999m)
        {
            throw new ArgumentException(
                "La cantidad de leche supera el límite permitido.");
        }

        if (decimal.Round(dto.CantidadLitros, 4) !=
            dto.CantidadLitros)
        {
            throw new ArgumentException(
                "La cantidad de leche admite un máximo de cuatro decimales.");
        }

        // ==========================================
        // CREAR REGISTRO DE ORDEÑO
        // ==========================================

        var ordeno = new Ordeno
        {
            ResId = dto.ResId,
            FechaOrdeno = dto.FechaOrdeno.Value,
            CantidadLitros = dto.CantidadLitros
        };

        // ==========================================
        // GUARDAR PRODUCCIÓN EN LA BASE DE DATOS
        // ==========================================

        _context.Ordenos.Add(ordeno);

        await _context.SaveChangesAsync();

        // ==========================================
        // DEVOLVER INFORMACIÓN REGISTRADA
        // ==========================================

        return new OrdenoRespuestaDto
        {
            Id = ordeno.Id,
            ResId = ordeno.ResId,
            CodigoRes = res.Codigo,
            FechaOrdeno = ordeno.FechaOrdeno,
            CantidadLitros = ordeno.CantidadLitros
        };
    }
}