using FinanceDashboard.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FinanceDashboard.Api.Data;

public static class DbInitializer
{
    public const string DemoEmail = "demo@financedashboard.local";
    public const string DemoPassword = "DemoPassword123!";

    public static async Task SeedAsync(AppDbContext dbContext, CancellationToken ct = default)
    {
        var emailNormalizado = DemoEmail.Trim().ToLowerInvariant();

        // 1. Usuario demo (idempotente por email único)
        var usuario = await dbContext.Usuarios
            .FirstOrDefaultAsync(u => u.Email == emailNormalizado, ct);

        if (usuario is null)
        {
            usuario = new Usuario
            {
                Nombre = "Usuario Demo",
                Email = emailNormalizado,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(DemoPassword),
                FechaAlta = DateTime.UtcNow
            };

            dbContext.Usuarios.Add(usuario);
            await dbContext.SaveChangesAsync(ct);
        }

        // 2. Categorías base (idempotentes por usuario_id + nombre + tipo)
        var categoriasExistentes = await dbContext.Categorias
            .Where(c => c.UsuarioId == usuario.Id)
            .ToListAsync(ct);

        var categoriasDefinidas = new[]
        {
            ("Salario", "ingreso"),
            ("Freelance", "ingreso"),
            ("Vivienda", "egreso"),
            ("Alimentación", "egreso"),
            ("Transporte", "egreso"),
            ("Servicios", "egreso"),
            ("Ocio", "egreso")
        };

        foreach (var (nombre, tipo) in categoriasDefinidas)
        {
            var yaExiste = categoriasExistentes.Any(c =>
                c.Nombre == nombre && c.Tipo == tipo);

            if (!yaExiste)
            {
                var categoria = new Categoria
                {
                    UsuarioId = usuario.Id,
                    Nombre = nombre,
                    Tipo = tipo
                };

                dbContext.Categorias.Add(categoria);
                categoriasExistentes.Add(categoria);
            }
        }

        await dbContext.SaveChangesAsync(ct);

        var salario = categoriasExistentes.First(c => c.Nombre == "Salario" && c.Tipo == "ingreso");
        var vivienda = categoriasExistentes.First(c => c.Nombre == "Vivienda" && c.Tipo == "egreso");
        var alimentacion = categoriasExistentes.First(c => c.Nombre == "Alimentación" && c.Tipo == "egreso");
        var transporte = categoriasExistentes.First(c => c.Nombre == "Transporte" && c.Tipo == "egreso");
        var ocio = categoriasExistentes.First(c => c.Nombre == "Ocio" && c.Tipo == "egreso");

        // 3. Presupuestos del mes actual (idempotentes por usuario + categoria + mes + anio)
        var hoyUtc = DateOnly.FromDateTime(DateTime.UtcNow);
        var mes = hoyUtc.Month;
        var anio = hoyUtc.Year;

        var presupuestosExistentes = await dbContext.Presupuestos
            .Where(p => p.UsuarioId == usuario.Id && p.Mes == mes && p.Anio == anio)
            .ToListAsync(ct);

        var presupuestosDefinidos = new[]
        {
            (vivienda.Id, 350000.00m),
            (alimentacion.Id, 180000.00m),
            (transporte.Id, 65000.00m),
            (ocio.Id, 70000.00m)
        };

        foreach (var (categoriaId, limite) in presupuestosDefinidos)
        {
            var yaExiste = presupuestosExistentes.Any(p => p.CategoriaId == categoriaId);

            if (!yaExiste)
            {
                dbContext.Presupuestos.Add(new Presupuesto
                {
                    UsuarioId = usuario.Id,
                    CategoriaId = categoriaId,
                    MontoLimite = limite,
                    Mes = mes,
                    Anio = anio
                });
            }
        }

        await dbContext.SaveChangesAsync(ct);

        // 4. Transacciones base (todas confirmadas, alineadas con la regla 5 del MVP)
        var transaccionesExistentes = await dbContext.Transacciones
            .Where(t => t.UsuarioId == usuario.Id)
            .ToListAsync(ct);

        var fechaSalario = new DateOnly(anio, mes, 1);
        var fechaAlquiler = new DateOnly(anio, mes, 5);

        var transaccionesDefinidas = new[]
        {
            new
            {
                CategoriaId = salario.Id,
                Tipo = "ingreso",
                Monto = 1200000.00m,
                Fecha = fechaSalario,
                Descripcion = "Acreditación mensual",
                Origen = "manual",
                Estado = "confirmado",
                DetalleAuditoria = "Seed demo (manual/confirmado): Acreditación mensual"
            },
            new
            {
                CategoriaId = vivienda.Id,
                Tipo = "egreso",
                Monto = 320000.00m,
                Fecha = fechaAlquiler,
                Descripcion = "Alquiler departamento",
                Origen = "manual",
                Estado = "confirmado",
                DetalleAuditoria = "Seed demo (manual/confirmado): Alquiler departamento"
            },
            new
            {
                CategoriaId = alimentacion.Id,
                Tipo = "egreso",
                Monto = 48500.00m,
                Fecha = hoyUtc,
                Descripcion = "Compra supermercado",
                Origen = "ia",
                Estado = "confirmado",
                DetalleAuditoria = "Seed demo (ia/confirmado): Compra supermercado"
            }
        };

        var nuevasTransacciones = new List<(Transaccion Tx, string DetalleAuditoria)>();

        foreach (var item in transaccionesDefinidas)
        {
            var yaExiste = transaccionesExistentes.Any(t =>
                t.CategoriaId == item.CategoriaId &&
                t.Tipo == item.Tipo &&
                t.Monto == item.Monto &&
                t.Fecha == item.Fecha &&
                t.Descripcion == item.Descripcion);

            if (!yaExiste)
            {
                var tx = new Transaccion
                {
                    UsuarioId = usuario.Id,
                    CategoriaId = item.CategoriaId,
                    Tipo = item.Tipo,
                    Monto = item.Monto,
                    Fecha = item.Fecha,
                    Descripcion = item.Descripcion,
                    Origen = item.Origen,
                    Estado = item.Estado,
                    FechaCreacion = DateTime.UtcNow
                };

                dbContext.Transacciones.Add(tx);
                nuevasTransacciones.Add((tx, item.DetalleAuditoria));
            }
        }

        if (nuevasTransacciones.Count > 0)
        {
            await dbContext.SaveChangesAsync(ct);

            foreach (var (tx, detalle) in nuevasTransacciones)
            {
                dbContext.Auditorias.Add(new Auditoria
                {
                    TransaccionId = tx.Id,
                    Accion = "crear",
                    Detalle = detalle,
                    Fecha = DateTime.UtcNow
                });
            }

            await dbContext.SaveChangesAsync(ct);
        }
    }
}