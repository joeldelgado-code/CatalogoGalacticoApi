
using CatalogoGalacticoApi.Configuracion;
using CatalogoGalacticoApi.Data;
using CatalogoGalacticoApi.Models;
using CatalogoGalacticoApi.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Text;
using System.Threading.RateLimiting;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// SERILOG
builder.Host.UseSerilog((contexto, configuracion) => configuracion
    .ReadFrom.Configuration(contexto.Configuration)
    .Enrich.FromLogContext());

// CONEXIÓN A MYSQL
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Falta la cadena de conexión DefaultConnection");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(
        connectionString,
        new MySqlServerVersion(new Version(8, 0, 46)),
        mySqlOptions => mySqlOptions.EnableRetryOnFailure()
    ));

// CONTROLLERS Y OPENAPI
builder.Services.AddControllers();

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        var components = document.Components ??= new OpenApiComponents();

        var securitySchemes = components.SecuritySchemes ??=
            new Dictionary<string, IOpenApiSecurityScheme>();

        securitySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Introduzca el token JWT obtenido desde /api/Auth/login."
        };

        return Task.CompletedTask;
    });
});

// INYECCIÓN DE DEPENDENCIAS
builder.Services.AddScoped<IPersonajeService, PersonajeService>();
builder.Services.AddScoped<ICardPersonajeService, CardPersonajeService>();
builder.Services.AddScoped<IEventoService, EventoService>();
builder.Services.AddScoped<IEstadisticaPersonajeService, EstadisticaPersonajeService>();
builder.Services.AddScoped<IUsuarioService, UsuarioService>();

builder.Services.AddSingleton<ICifradoService, CifradoService>();

// AUTENTICACIÓN Y USUARIOS
builder.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddSingleton<ITokenService, TokenService>();

// CONFIGURACIÓN JWT
var jwtSeccion = builder.Configuration.GetSection(JwtOpciones.Seccion);

builder.Services.Configure<JwtOpciones>(jwtSeccion);

var jwtOpciones = jwtSeccion.Get<JwtOpciones>()
    ?? throw new InvalidOperationException("Falta la configuración JWT");

var jwtClave = jwtOpciones.ObtenerBytesClave();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOpciones.Emisor,

            ValidateAudience = true,
            ValidAudience = jwtOpciones.Audiencia,

            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(jwtClave),

            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,

            RoleClaimType = "role",
            NameClaimType = "name"
        };
    });

builder.Services.AddAuthorization();

// LIMITACIÓN DE INTENTOS DE LOGIN
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy("login", contexto =>
    {
        var cliente = contexto.Connection.RemoteIpAddress?.ToString()
            ?? "desconocido";

        return RateLimitPartition.GetFixedWindowLimiter(
            cliente,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            });
    });
});

var app = builder.Build();

// CREAR ADMINISTRADOR INICIAL SI NO EXISTE
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    if (!await db.Usuarios.AnyAsync())
    {
        var adminUsuario = app.Configuration["Admin:Usuario"];
        var adminClave = app.Configuration["Admin:Clave"];

        if (!string.IsNullOrWhiteSpace(adminUsuario) &&
            !string.IsNullOrWhiteSpace(adminClave))
        {
            var hasher = scope.ServiceProvider
                .GetRequiredService<IPasswordHasher<Usuario>>();

            var admin = new Usuario
            {
                NombreUsuario = adminUsuario.Trim(),
                Rol = "Administrador"
            };

            admin.PasswordHash = hasher.HashPassword(admin, adminClave);

            db.Usuarios.Add(admin);

            await db.SaveChangesAsync();

            app.Logger.LogInformation(
                "Se creó el administrador inicial"
            );
        }
        else
        {
            app.Logger.LogWarning(
                "No hay usuarios y faltan Admin:Usuario / Admin:Clave para crear el administrador inicial"
            );
        }
    }
}

// SWAGGER
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint(
            "/openapi/v1.json",
            "Catálogo Galáctico API v1"
        );
    });
}

app.UseHttpsRedirection();

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
