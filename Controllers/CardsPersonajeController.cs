
using CatalogoGalacticoApi.Dtos;
using CatalogoGalacticoApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace CatalogoGalacticoApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CardsPersonajeController : ControllerBase
{
    private readonly ICardPersonajeService _cardService;

    public CardsPersonajeController(ICardPersonajeService cardService)
    {
        _cardService = cardService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<CardPersonajeDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<CardPersonajeDto>>> Listar()
    {
        var cards = await _cardService.ListarAsync();
        return Ok(cards);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(CardPersonajeDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CardPersonajeDto>> ObtenerPorId(int id)
    {
        var card = await _cardService.ObtenerPorIdAsync(id);

        if (card is null)
            return NotFound();

        return Ok(card);
    }

    [HttpPost]
    [ProducesResponseType(typeof(CardPersonajeDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CardPersonajeDto>> Crear(CardPersonajeCrearDto dto)
    {
        try
        {
            var card = await _cardService.CrearAsync(dto);

            return CreatedAtAction(
                nameof(ObtenerPorId),
                new { id = card.Id },
                card);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { mensaje = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { mensaje = ex.Message });
        }
    }
}
