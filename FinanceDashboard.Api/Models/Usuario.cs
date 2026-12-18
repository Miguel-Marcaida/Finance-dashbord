using System.Data.Common;
using System.Transactions;

namespace FinanceDashboard.Api.Models;

public class Usuario
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; }= string.Empty;
    public string Nombre { get; set; } = string.Empty;

    public DateTime FechaAlta { get; set; } = DateTime.UtcNow;

    //NAvegacion
    public ICollection<Categoria> Categorias { get; set; }= new List<Categoria>();
    public ICollection<Transaccion> Transacciones { get; set; }= new List<Transaccion>();
    public ICollection<Presupuesto> Presupuestos { get; set; }= new List<Presupuesto>();


}
