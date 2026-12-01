
using CatalogoGalacticoApi.Data;
using CatalogoGalacticoApi.Dtos;
using CatalogoGalacticoApi.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CatalogoGalacticoApi.Services;

public interface IAuthService
{
    Task<LoginRespuestaDto?> LoginAsync(LoginDto dto);
}

public class AuthService : IAuthService
{
    // Hash ficticio para evitar diferencias de tiempo
    // cuando el usuario no existe.
    private static readonly Lazy<string> HashFicticio = new(() =>
        new PasswordHasher<Usuario>().HashPassword(
            new Usuario(),
            Guid.NewGuid().ToString()
        )
    );

    private readonly AppDbContext _db;
    private readonly IPasswordHasher<Usuario> _hasher;
    private readonly ITokenService _tokens;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        AppDbContext db,
        IPasswordHasher<Usuario> hasher,
        ITokenService tokens,
        ILogger<AuthService> logger)
    {
        _db = db;
        _hasher = hasher;
        _tokens = tokens;
        _logger = logger;
    }

    public async Task<LoginRespuestaDto?> LoginAsync(LoginDto dto)
    {
        var nombreUsuario = dto.NombreUsuario.Trim();

        // Buscar al usuario en la base de datos.
        var usuario = await _db.Usuarios
            .FirstOrDefaultAsync(u => u.NombreUsuario == nombreUsuario);

        // Si no existe, verificar una contraseña contra un hash ficticio.
        if (usuario is null)
        {
            _hasher.VerifyHashedPassword(
                new Usuario(),
                HashFicticio.Value,
                dto.Password
            );

            _logger.LogWarning(
                "Intento de login fallido: usuario inexistente"
            );

            return null;
        }

        // Verificar la contraseña contra el hash almacenado.
        var resultado = _hasher.VerifyHashedPassword(
            usuario,
            usuario.PasswordHash,
            dto.Password
        );

        if (resultado == PasswordVerificationResult.Failed)
        {
            _logger.LogWarning(
                "Intento de login fallido para el usuario {UsuarioId}",
                usuario.Id
            );

            return null;
        }

        // Actualizar el hash si los parámetros de seguridad cambiaron.
        if (resultado == PasswordVerificationResult.SuccessRehashNeeded)
        {
            usuario.PasswordHash = _hasher.HashPassword(
                usuario,
                dto.Password
            );

            await _db.SaveChangesAsync();

            _logger.LogInformation(
                "Se actualizó el hash del usuario {UsuarioId}",
                usuario.Id
            );
        }

        // Generar el JWT.
        var (token, expira) = _tokens.Generar(usuario);

        _logger.LogInformation(
            "Login correcto para el usuario {UsuarioId}",
            usuario.Id
        );

        return new LoginRespuestaDto
        {
            Token = token,
            Expira = expira,
            NombreUsuario = usuario.NombreUsuario,
            Rol = usuario.Rol
        };
    }
}
