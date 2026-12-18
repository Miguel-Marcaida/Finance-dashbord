namespace FinanceDashboard.Api.Models;

public class Transaccion
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public int CategoriaId { get; set; }
    public string Tipo { get; set; } = string.Empty; // "ingreso" | "egreso"
    public decimal Monto { get; set; }
    public DateOnly Fecha { get; set; }
    public string Descripcion { get; set; } = string.Empty;
    public string Origen { get; set; } = string.Empty; // "manual" | "ia" (asignado en Service)
    public string Estado { get; set; } = string.Empty; // "confirmado" | "pendiente" (asignado en Service)
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;

    // Navegación
    public Usuario Usuario { get; set; } = null!;
    public Categoria Categoria { get; set; } = null!;
    public ICollection<Auditoria> Auditorias { get; set; } = new List<Auditoria>();
}