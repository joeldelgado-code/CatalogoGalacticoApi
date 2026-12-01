using CatalogoGalacticoApi.Dtos;
using CatalogoGalacticoApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace CatalogoGalacticoApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class EventosController : ControllerBase
{
    private readonly IEventoService _eventoService;

    public EventosController(IEventoService eventoService)
    {
        _eventoService = eventoService;
    }

    private int UsuarioId =>
        int.Parse(User.FindFirstValue("sub")!);

    private bool EsAdministrador =>
        User.IsInRole("Administrador");

    [HttpGet]
    public async Task<ActionResult<IEnumerable<EventoDto>>> Listar()
    {
        var eventos = await _eventoService.ListarAsync(
            UsuarioId, EsAdministrador);

        return Ok(eventos);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<EventoDto>> ObtenerPorId(int id)
    {
        var evento = await _eventoService.ObtenerPorIdAsync(
            id, UsuarioId, EsAdministrador);

        if (evento is null)
        {
            return NotFound();
        }

        return Ok(evento);
    }

    [HttpPost]
    public async Task<ActionResult<EventoDto>> Crear(EventoCrearDto dto)
    {
        try
        {
            var evento = await _eventoService.CrearAsync(dto, UsuarioId);

            return CreatedAtAction(
                nameof(ObtenerPorId),
                new { id = evento.Id },
                evento);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { mensaje = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { mensaje = ex.Message });
        }
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Actualizar(
        int id, EventoActualizarDto dto)
    {
        var evento = await _eventoService.ActualizarAsync(
            id, dto, UsuarioId, EsAdministrador);

        if (evento is null)
        {
            return NotFound();
        }

        return NoContent();
    }

    [HttpPost("{id:int}/simular")]
    public async Task<ActionResult<SimulacionEventoDto>> Simular(int id)
    {
        try
        {
            var resultado = await _eventoService.SimularAsync(
                id, UsuarioId, EsAdministrador);

            return Ok(resultado);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { mensaje = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { mensaje = ex.Message });
        }
    }
}