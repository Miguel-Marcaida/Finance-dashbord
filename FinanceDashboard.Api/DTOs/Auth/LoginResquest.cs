using System.ComponentModel.DataAnnotations;

namespace FinanceDashboard.Api.DTOs.Auth;

public record LoginRequest(
    [Required, EmailAddress, MaxLength(255)] string Email,
    [Required] string Password
);