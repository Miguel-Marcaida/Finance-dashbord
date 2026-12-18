namespace FinanceDashboard.Api.DTOs.Auth;

public record AuthResponse(
    int UsuarioId,
    string Nombre,
    string Email,
    string Token,
    DateTime ExpiraEnUtc
);