namespace FinanceDashboard.Api.Models;

public class Auditoria
{
    public int Id { get; set; }
    public int? TransaccionId { get; set; } // Nullable para ON DELETE SET NULL
    public string Accion { get; set; } = string.Empty; // "crear" | "editar" | "borrar"
    public string Detalle { get; set; } = string.Empty;
    public DateTime Fecha { get; set; } = DateTime.UtcNow;

    // Navegación
    public Transaccion? Transaccion { get; set; }
}