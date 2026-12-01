
using CatalogoGalacticoApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace CatalogoGalacticoApi.Controllers;

[ApiController]
[Route("api/estadisticas")]
[Authorize]
public class EstadisticasController : ControllerBase
{
    private readonly IEstadisticaPersonajeService _service;

    public EstadisticasController(IEstadisticaPersonajeService service)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar()
    {
        var estadisticas = await _service.ListarAsync();
        return Ok(estadisticas);
    }

    [HttpGet("{personajeId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerPorPersonaje(int personajeId)
    {
        var estadistica = await _service.ObtenerPorPersonajeAsync(personajeId);

        if (estadistica is null)
            return NotFound(new { mensaje = "No se encontraron estadísticas para este personaje." });

        return Ok(estadistica);
    }

    [HttpGet("ranking/eventos")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> RankingPorEventos()
    {
        var ranking = await _service.RankingPorEventosAsync();
        return Ok(ranking);
    }
}
