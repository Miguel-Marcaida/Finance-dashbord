# Modelo de Datos, Restricciones y Reglas de Negocio — Finance Dashboard v2

## DER actualizado

```mermaid
erDiagram
    USUARIOS ||--o{ CATEGORIAS : posee
    USUARIOS ||--o{ TRANSACCIONES : registra
    USUARIOS ||--o{ PRESUPUESTOS : define
    CATEGORIAS ||--o{ TRANSACCIONES : clasifica
    CATEGORIAS ||--o{ PRESUPUESTOS : limita
    TRANSACCIONES ||--o{ AUDITORIAS : genera

    USUARIOS {
        int id PK
        string email UK
        string password_hash
        string nombre
        timestamptz fecha_alta
    }

    CATEGORIAS {
        int id PK
        int usuario_id FK
        string nombre
        string tipo "ingreso | egreso"
    }

    TRANSACCIONES {
        int id PK
        int usuario_id FK
        int categoria_id FK
        string tipo "ingreso | egreso"
        decimal monto
        date fecha
        string descripcion
        string origen "manual | ia"
        string estado "confirmado | pendiente"
        timestamptz fecha_creacion
    }

    PRESUPUESTOS {
        int id PK
        int usuario_id FK
        int categoria_id FK
        decimal monto_limite
        int mes
        int anio
    }

    AUDITORIAS {
        int id PK
        int transaccion_id FK "nullable, ON DELETE SET NULL"
        string accion "crear | editar | borrar"
        string detalle
        timestamptz fecha
    }

```

> **Cambio en el DER:** `transaccion_id` es nullable (`int?`) y la relación con `TRANSACCIONES` usa `ON DELETE SET NULL`. En Mermaid no se puede expresar el `ON DELETE` en la línea de relación, por lo que queda anotado como comentario en el campo y detallado en la tabla de restricciones.

> **Nota sobre tipos de fecha:** en PostgreSQL, las columnas `fecha_alta`, `fecha_creacion` y `fecha` (de `Auditorias`) se mapean como `timestamp with time zone` (`timestamptz`) para preservar la zona horaria. La columna `Transacciones.fecha` usa `date` (sin hora).

## Restricciones de EF Core / PostgreSQL

| Tabla           | Restricción                                    | Configuración EF Core                                                                                                         |
| --------------- | ---------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------- |
| `Usuarios`      | `UNIQUE (email)`                               | `HasIndex(u => u.Email).IsUnique()`                                                                                           |
| `Categorias`    | `UNIQUE (usuario_id, nombre, tipo)`            | `HasIndex(c => new { c.UsuarioId, c.Nombre, c.Tipo }).IsUnique()`                                                             |
| `Presupuestos`  | `UNIQUE (usuario_id, categoria_id, mes, anio)` | `HasIndex(p => new { p.UsuarioId, p.CategoriaId, p.Mes, p.Anio }).IsUnique()`                                                 |
| `Transacciones` | Precisión de monto                             | `HasPrecision(18, 2)`                                                                                                         |
| `Transacciones` | `CHECK (monto > 0)`                            | `ToTable(t => t.HasCheckConstraint("CK_Transacciones_Monto", "monto > 0"))`                                                   |
| `Transacciones` | `CHECK (tipo IN ('ingreso','egreso'))`         | `ToTable(t => t.HasCheckConstraint("CK_Transacciones_Tipo", "tipo IN ('ingreso','egreso')"))`                                 |
| `Transacciones` | `CHECK (origen IN ('manual','ia'))`            | `ToTable(t => t.HasCheckConstraint("CK_Transacciones_Origen", "origen IN ('manual','ia')"))`                                  |
| `Transacciones` | `CHECK (estado IN ('confirmado','pendiente'))` | `ToTable(t => t.HasCheckConstraint("CK_Transacciones_Estado", "estado IN ('confirmado','pendiente')"))`                       |
| `Transacciones` | Índice `(usuario_id, fecha)`                   | `HasIndex(t => new { t.UsuarioId, t.Fecha })`                                                                                 |
| `Transacciones` | Índice `(usuario_id, categoria_id)`            | `HasIndex(t => new { t.UsuarioId, t.CategoriaId })`                                                                           |
| `Auditorias`    | Índice `(transaccion_id)`                      | `HasIndex(a => a.TransaccionId)`                                                                                              |
| `Auditorias`    | FK `transaccion_id` con `ON DELETE SET NULL`   | `HasOne(a => a.Transaccion).WithMany(t => t.Auditorias).HasForeignKey(a => a.TransaccionId).OnDelete(DeleteBehavior.SetNull)` |
| `Presupuestos`  | `CHECK (anio BETWEEN 2000 AND 2100)`           | `ToTable(t => t.HasCheckConstraint("CK_Presupuestos_Anio", "anio BETWEEN 2000 AND 2100"))`                                    |

> **Notas:**
>
> - `Transacciones.monto` se configura con `HasPrecision(18, 2)` para mapear a `numeric(18,2)` en PostgreSQL y evitar pérdida de decimales.
> - `Auditorias.transaccion_id` debe ser `int?` (nullable) en la clase `Auditoria` para que `DeleteBehavior.SetNull` funcione. Todo se aplica mediante migraciones de EF Core, sin crear objetos a mano en la base.

## Reglas de negocio finales (8)

1. **Monto positivo:** toda transacción debe tener `monto > 0`. Se valida en el servicio y con `CHECK` en la base.

2. **Categoría del mismo usuario:** una transacción solo puede asociarse a una categoría que pertenezca al mismo `usuario_id`. Se valida en el servicio (no se confía solo en la FK).

3. **No borrar categoría con transacciones:** si una categoría tiene transacciones asociadas, no se puede borrar sin reasignarlas antes a otra categoría. Se valida en el servicio.

4. **Aislamiento por usuario:** cada usuario solo puede leer, editar o borrar sus propios registros. Se valida en el servicio (filtrando por `usuario_id` del token JWT).

5. **IA = propuesta, no persistencia (opción A):** el endpoint `POST /api/ia/parsear-movimiento` no inserta en `Transacciones`. Devuelve la propuesta al frontend. El usuario revisa/corrige y, al confirmar, se persiste con `origen = "ia"` y `estado = "confirmado"`. El estado `pendiente` queda reservado para v2.1 (borradores persistidos); en el MVP no se usa.

6. **Unicidad de presupuesto:** un usuario no puede tener dos presupuestos para la misma categoría, mes y año. Se valida con índice único compuesto.

7. **Unicidad de categoría:** un usuario no puede tener dos categorías con el mismo nombre y tipo. Se valida con índice único compuesto.

8. **Auditoría y borrado:** cuando se crea, edita o borra una transacción, se registra una fila en `Auditorias` con `accion`, `detalle` y `fecha`. `Auditorias.transaccion_id` es nullable con `DeleteBehavior.SetNull`: si se borra la transacción, la auditoría se conserva con `transaccion_id = NULL`. Si la transacción viene de una propuesta de IA confirmada, `accion = "crear"` y `detalle` indica el origen (`"creada desde propuesta IA"`).
