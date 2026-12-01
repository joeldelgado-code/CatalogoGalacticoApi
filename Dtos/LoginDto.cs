using System.ComponentModel.DataAnnotations;

namespace CatalogoGalacticoApi.Dtos;

public class LoginDto
{
    [Required(ErrorMessage = "El nombre de usuario es obligatorio")]
    public string NombreUsuario { get; set; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es obligatoria")]
    public string Password { get; set; } = string.Empty;
}