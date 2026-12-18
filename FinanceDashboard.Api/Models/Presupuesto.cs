namespace FinanceDashboard.Api.Models;

public class Presupuesto
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public int CategoriaId { get; set; }
    public decimal MontoLimite { get; set; }
    public int Mes { get; set; } // 1..12
    public int Anio { get; set; }

    // Navegación
    public Usuario Usuario { get; set; } = null!;
    public Categoria Categoria { get; set; } = null!;
}