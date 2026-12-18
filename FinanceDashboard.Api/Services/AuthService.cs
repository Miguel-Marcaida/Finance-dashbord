using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FinanceDashboard.Api.Data;
using FinanceDashboard.Api.DTOs.Auth;
using FinanceDashboard.Api.Models;
using FinanceDashboard.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace FinanceDashboard.Api.Services;

public class AuthService : IAuthService
{
    private readonly AppDbContext _dbContext;
    private readonly IConfiguration _configuration;

    public AuthService(AppDbContext dbContext, IConfiguration configuration)
    {
        _dbContext = dbContext;
        _configuration = configuration;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        var emailNormalizado = NormalizarEmail(request.Email);
        var nombreNormalizado = request.Nombre.Trim();

        var existeEmail = await _dbContext.Usuarios
            .AnyAsync(u => u.Email == emailNormalizado, ct);

        if (existeEmail)
        {
            throw new InvalidOperationException("Ya existe un usuario registrado con ese email.");
        }

        var usuario = new Usuario
        {
            Nombre = nombreNormalizado,
            Email = emailNormalizado,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            FechaAlta = DateTime.UtcNow
        };

        _dbContext.Usuarios.Add(usuario);

        try
        {
            await _dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new InvalidOperationException("Ya existe un usuario registrado con ese email.");
        }

        return GenerarAuthResponse(usuario);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var emailNormalizado = NormalizarEmail(request.Email);

        var usuario = await _dbContext.Usuarios
            .FirstOrDefaultAsync(u => u.Email == emailNormalizado, ct);

        if (usuario is null || !BCrypt.Net.BCrypt.Verify(request.Password, usuario.PasswordHash))
        {
            throw new UnauthorizedAccessException("Credenciales inválidas.");
        }

        return GenerarAuthResponse(usuario);
    }

    private static string NormalizarEmail(string email) => email.Trim().ToLowerInvariant();

    private AuthResponse GenerarAuthResponse(Usuario usuario)
    {
        var jwtKey = _configuration["Jwt:Key"]
            ?? throw new InvalidOperationException("Falta Jwt:Key en la configuración.");
        var jwtIssuer = _configuration["Jwt:Issuer"]
            ?? throw new InvalidOperationException("Falta Jwt:Issuer en la configuración.");
        var jwtAudience = _configuration["Jwt:Audience"]
            ?? throw new InvalidOperationException("Falta Jwt:Audience en la configuración.");

        var horasExpiracion = int.TryParse(_configuration["Jwt:ExpirationHours"], out var h) && h > 0
            ? h
            : 24;

        var expiraEnUtc = DateTime.UtcNow.AddHours(horasExpiracion);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, usuario.Email),
            new(ClaimTypes.Name, usuario.Nombre)
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var tokenDescriptor = new JwtSecurityToken(
            issuer: jwtIssuer,
            audience: jwtAudience,
            claims: claims,
            expires: expiraEnUtc,
            signingCredentials: credentials
        );

        var tokenString = new JwtSecurityTokenHandler().WriteToken(tokenDescriptor);

        return new AuthResponse(
            UsuarioId: usuario.Id,
            Nombre: usuario.Nombre,
            Email: usuario.Email,
            Token: tokenString,
            ExpiraEnUtc: expiraEnUtc
        );
    }
}