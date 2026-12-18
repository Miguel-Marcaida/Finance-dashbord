using System.ComponentModel.DataAnnotations;

namespace FinanceDashboard.Api.DTOs.Auth;

public record RegisterRequest(
    [Required, MaxLength(150)] string Nombre,
    [Required, EmailAddress, MaxLength(255)] string Email,
    [Required, MinLength(8), MaxLength(100)] string Password
);