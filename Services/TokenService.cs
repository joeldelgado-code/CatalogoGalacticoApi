
using CatalogoGalacticoApi.Configuracion;
using CatalogoGalacticoApi.Models;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace CatalogoGalacticoApi.Services;

public interface ITokenService
{
    (string Token, DateTime Expira) Generar(Usuario usuario);
}

public class TokenService : ITokenService
{
    private readonly JwtOpciones _opciones;
    private readonly SigningCredentials _credenciales;
    private readonly JwtSecurityTokenHandler _manejador = new();

    public TokenService(IOptions<JwtOpciones> opciones)
    {
        _opciones = opciones.Value;

        _credenciales = new SigningCredentials(
            new SymmetricSecurityKey(_opciones.ObtenerBytesClave()),
            SecurityAlgorithms.HmacSha256
        );
    }

    public (string Token, DateTime Expira) Generar(Usuario usuario)
    {
        var expira = DateTime.UtcNow.AddMinutes(
            _opciones.MinutosExpiracion
        );

        var claims = new[]
        {
            new Claim(
                JwtRegisteredClaimNames.Sub,
                usuario.Id.ToString()
            ),
            new Claim("name", usuario.NombreUsuario),
            new Claim("role", usuario.Rol)
        };

        var token = new JwtSecurityToken(
            issuer: _opciones.Emisor,
            audience: _opciones.Audiencia,
            claims: claims,
            expires: expira,
            signingCredentials: _credenciales
        );

        return (
            _manejador.WriteToken(token),
            expira
        );
    }
}
