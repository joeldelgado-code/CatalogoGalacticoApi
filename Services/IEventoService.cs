using CatalogoGalacticoApi.Dtos;

namespace CatalogoGalacticoApi.Services;

public interface IEventoService
{
    Task<IEnumerable<EventoDto>> ListarAsync(
        int usuarioId, bool esAdministrador);

    Task<EventoDto?> ObtenerPorIdAsync(
        int id, int usuarioId, bool esAdministrador);

    Task<IEnumerable<EventoDto>> ListarPorPersonajeAsync(
        int personajeId, int usuarioId, bool esAdministrador);

    Task<EventoDto> CrearAsync(
        EventoCrearDto dto, int usuarioId);

    Task<EventoDto?> ActualizarAsync(
        int id, EventoActualizarDto dto,
        int usuarioId, bool esAdministrador);

    Task<SimulacionEventoDto> SimularAsync(
        int id, int usuarioId, bool esAdministrador);
}