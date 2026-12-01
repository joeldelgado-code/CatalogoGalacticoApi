
using CatalogoGalacticoApi.Dtos;
using CatalogoGalacticoApi.Models;
using CatalogoGalacticoApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace CatalogoGalacticoApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PersonajesController : ControllerBase
{
    private readonly IPersonajeService _personajeService;
    private readonly IEventoService _eventoService;

    public PersonajesController(
        IPersonajeService personajeService,
        IEventoService eventoService)
    {
        _personajeService = personajeService;
        _eventoService = eventoService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<PersonajeDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<PersonajeDto>>> Listar(
        [FromQuery] Faccion? faccion,
        [FromQuery] bool? fuerzaSensitivo)
    {
        var personajes = await _personajeService.ListarAsync(
            faccion, fuerzaSensitivo);

        return Ok(personajes);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(PersonajeDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PersonajeDto>> ObtenerPorId(int id)
    {
        var personaje = await _personajeService.ObtenerPorIdAsync(id);

        if (personaje is null)
            return NotFound();

        return Ok(personaje);
    }

    [HttpGet("{id:int}/eventos")]
    [ProducesResponseType(typeof(IEnumerable<EventoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IEnumerable<EventoDto>>> ListarEventos(int id)
    {
        try
        {
            var claimUsuarioId = User.FindFirst("sub")?.Value;

            if (!int.TryParse(claimUsuarioId, out var usuarioId))
            {
                return Unauthorized();
            }

            var esAdministrador = User.IsInRole("Administrador");

            var eventos = await _eventoService.ListarPorPersonajeAsync(
                id,
                usuarioId,
                esAdministrador
            );

            return Ok(eventos);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new
            {
                mensaje = "El personaje no existe."
            });
        }
    }

    [HttpPost]
    [ProducesResponseType(typeof(PersonajeDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PersonajeDto>> Crear(PersonajeCrearDto dto)
    {
        var personaje = await _personajeService.CrearAsync(dto);

        return CreatedAtAction(
            nameof(ObtenerPorId),
            new { id = personaje.Id },
            personaje);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Actualizar(int id, PersonajeCrearDto dto)
    {
        var actualizado = await _personajeService.ActualizarAsync(id, dto);

        if (!actualizado)
            return NotFound();

        return NoContent();
    }

    [HttpGet("ranking")]
    [ProducesResponseType(typeof(IEnumerable<PersonajeRankingDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IEnumerable<PersonajeRankingDto>>> ObtenerRanking(
        [FromQuery] string por = "poder")
    {
        if (por != "poder")
        {
            return BadRequest(new
            {
                mensaje = "El criterio de ranking no es válido."
            });
        }

        var ranking = await _personajeService.ObtenerRankingPorPoderAsync();

        return Ok(ranking);
    }
}
