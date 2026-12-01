
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace CatalogoGalacticoApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IConfiguration _configuration;

    public AuthController(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public IActionResult Login([FromBody] LoginRequest request)
    {
        var usuario = _configuration["Admin:Usuario"];
        var clave = _configuration["Admin:Clave"];

        if (request.Usuario != usuario || request.Clave != clave)
        {
            return Unauthorized(new
            {
                mensaje = "Usuario o contraseña incorrectos"
            });
        }

        var jwtClave = _configuration["Jwt:Clave"]!;
        var emisor = _configuration["Jwt:Emisor"]!;
        var audiencia = _configuration["Jwt:Audiencia"]!;
        var minutos = int.Parse(
            _configuration["Jwt:MinutosExpiracion"] ?? "30"
        );

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, usuario!),
            new Claim(JwtRegisteredClaimNames.Name, usuario!),
            new Claim(ClaimTypes.Role, "Administrador")
        };

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(jwtClave)
        );

        var credentials = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256
        );

        var expiracion = DateTime.UtcNow.AddMinutes(minutos);

        var token = new JwtSecurityToken(
            issuer: emisor,
            audience: audiencia,
            claims: claims,
            expires: expiracion,
            signingCredentials: credentials
        );

        return Ok(new
        {
            token = new JwtSecurityTokenHandler().WriteToken(token),
            expiracion
        });
    }
}

public class LoginRequest
{
    public string Usuario { get; set; } = string.Empty;
    public string Clave { get; set; } = string.Empty;
}
