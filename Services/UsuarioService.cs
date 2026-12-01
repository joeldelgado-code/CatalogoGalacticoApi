using CatalogoGalacticoApi.Data;
using CatalogoGalacticoApi.Dtos;
using CatalogoGalacticoApi.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CatalogoGalacticoApi.Services;

public interface IUsuarioService
{
    Task<UsuarioDto?> CrearAsync(UsuarioCrearDto dto);
}

public class UsuarioService : IUsuarioService
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher<Usuario> _hasher;

    public UsuarioService(
        AppDbContext db,
        IPasswordHasher<Usuario> hasher)
    {
        _db = db;
        _hasher = hasher;
    }

    public async Task<UsuarioDto?> CrearAsync(UsuarioCrearDto dto)
    {
        var nombreUsuario = dto.NombreUsuario.Trim();

        // Comprobar si ya existe el nombre de usuario.
        var existe = await _db.Usuarios
            .AnyAsync(u => u.NombreUsuario == nombreUsuario);

        if (existe)
        {
            return null;
        }

        // Crear el usuario con rol Usuario.
        var usuario = new Usuario
        {
            NombreUsuario = nombreUsuario,
            Rol = "Usuario"
        };

        // Convertir la contraseña en un hash.
        usuario.PasswordHash = _hasher.HashPassword(
            usuario,
            dto.Password
        );

        _db.Usuarios.Add(usuario);

        await _db.SaveChangesAsync();

        // Devolver solamente los datos públicos.
        return new UsuarioDto
        {
            Id = usuario.Id,
            NombreUsuario = usuario.NombreUsuario,
            Rol = usuario.Rol
        };
    }
}