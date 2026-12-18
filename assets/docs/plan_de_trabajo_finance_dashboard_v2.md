# Plan de Trabajo: Finance Dashboard v2 (Full Stack)

Hoja de ruta definitiva para evolucionar **Finance Dashboard** desde una aplicación cliente (`localStorage`) hacia un sistema **Full Stack** desplegado, documentado y testeado con enfoque de **Analista Programador**.

---

## 0. Decisiones de Arquitectura y Alcance Cerrado

### Stack del MVP
* **Backend:** ASP.NET Core (.NET 8) — separación simple en `Controllers/Endpoints`, `Services` (reglas de negocio) y `Data` (EF Core).
* **Base de Datos:** **PostgreSQL** (mismo motor en ambos entornos: instalación local de PostgreSQL para desarrollo, **Neon** en producción). Gestionada con **EF Core Migrations** (`Npgsql.EntityFrameworkCore.PostgreSQL`).
* **Frontend:** **JS Vanilla** (HTML/CSS/JS), manteniendo la interfaz actual y conectándola vía `fetch` a la API.
* **Testing:** **xUnit**.
* **Entornos y Secretos:**
  * **Local:** `appsettings.Development.json` / `dotnet user-secrets` (sin subir claves a Git).
  * **Producción:** Variables de entorno en Railway (connection string de Neon, JWT secret, API key del LLM, dominio permitido de CORS).
* **Despliegue (Costo $0):**
  * **Frontend:** Vercel.
  * **Backend:** Railway (plan Free).
  * **Base de Datos:** Neon PostgreSQL (plan Free).

### Fuera del Alcance del MVP (Post-v2)
* Migración a React o TypeScript.
* Docker y pipelines CI/CD con GitHub Actions.
* Roles complejos (admin, multi-empresa). Solo aislamiento de datos por usuario.
* SQL Server, SQLite, MongoDB.

---

## Fase 1 — Definición de Analista y Modelo de Datos

*Objetivo: Definir el modelo y las reglas antes de escribir código de la API.*

### Modelo Relacional (5 tablas core)
1. **`Usuarios`**: `id`, `email`, `password_hash`, `nombre`, `fecha_alta`
2. **`Categorias`**: `id`, `usuario_id`, `nombre`, `tipo` (`ingreso` / `egreso`)
3. **`Transacciones`**: `id`, `usuario_id`, `categoria_id`, `tipo`, `monto`, `fecha`, `descripcion`, `origen` (`manual` / `ia`), `estado` (`confirmado` / `pendiente`), `fecha_creacion`
4. **`Presupuestos`**: `id`, `usuario_id`, `categoria_id`, `monto_limite`, `mes`, `anio`
5. **`Auditorias`**: `id`, `transaccion_id`, `accion`, `detalle`, `fecha`

### Reglas de Negocio Explícitas
1. Todo movimiento debe tener `monto > 0` y pertenecer a una categoría del mismo usuario.
2. No se puede eliminar una categoría que tenga transacciones asociadas sin reasignarlas antes.
3. Cada usuario solo puede leer, editar o borrar sus propios registros.
4. Todo movimiento sugerido por IA nace en estado de propuesta/borrador y **nunca** se persiste sin confirmación humana.

### Entregable
* Diagrama DER (en Mermaid o Draw.io) + listado de reglas de negocio listo para el `README.md`.

---

## Fase 2 — Backend Core y Flujo Vertical (ASP.NET Core + EF Core)

*Objetivo: Hacer funcionar un circuito completo de punta a punta antes de ampliar.*

1. Configurar proyecto **.NET 8**, `DbContext` con EF Core apuntando a PostgreSQL y generar la primera migración (`dotnet ef migrations add InitialCreate`).
2. Implementar autenticación JWT (`POST /api/auth/register`, `POST /api/auth/login`) con expiración razonable (ej. 1 hora).
3. Implementar **seed idempotente** de un usuario demo con datos precargados (categorías, transacciones y presupuestos de ejemplo) que no se dupliquen al reiniciar la app.
4. Implementar endpoints mínimos del flujo principal:
   * `GET /api/transacciones` (filtros por mes, año y categoría).
   * `POST /api/transacciones`, `PUT /api/transacciones/{id}`, `DELETE /api/transacciones/{id}`.
   * `GET /api/dashboard/resumen?mes=&anio=` (agregaciones `SUM`, `GROUP BY`).
   * CRUD básico de `Categorias` y `Presupuestos`.
5. Exponer `GET /health` (health check).
6. Configurar **CORS** (`*` o localhost en desarrollo, dominio exacto de Vercel en producción).

### Entregable
* API funcional en local, probada en Swagger/Postman con validaciones y códigos HTTP correctos (`200`, `201`, `400`, `401`, `403/404`).

---

## Fase 3 — Migración del Frontend (`LocalStorage` → API)

*Objetivo: Conectar la interfaz existente a persistencia real.*

1. Reemplazar lecturas/escrituras de `localStorage` por llamadas `fetch` autenticadas (`Authorization: Bearer <token>`).
2. Agregar pantalla/modal de **Login y Registro** con un botón o credenciales visibles de **"Entrar como usuario demo"**.
3. Guardar token en `localStorage` controlando su expiración; si expira, redirigir a login.
4. Mantener la interfaz actual en **JS Vanilla**.

### Entregable
* Dashboard funcionando en local, persistiendo y leyendo datos reales desde PostgreSQL vía API.

---

## Fase 4 — Módulo Diferencial 2026 (IA Aplicada + Validación Humana)

*Objetivo: Integrar IA con criterio de ingeniería, control de costos y fallback.*

* **Contract-first:** Definir el contrato JSON de entrada/salida antes de escribir el prompt.
* **Alcance inicial:** Comenzar con **texto libre** (ej. *"Pagué 18.500 de luz en EDET hoy"*). Comprobantes/imágenes o PDFs quedan para una mejora posterior una vez estabilizado el flujo de texto.
* **Endpoint:** `POST /api/ia/parsear-movimiento`
  * Llama a la API del LLM con prompt estricto pidiendo salida en JSON estructurado (`monto`, `fecha`, `descripcion`, `categoria_sugerida`).
  * **Regla de oro:** Este endpoint **NO guarda en la base de datos**. Devuelve la propuesta al frontend para que el usuario revise/corrija en un formulario pre-cargado y confirme llamando a `POST /api/transacciones` con `origen = "ia"`.
* **Fallback obligatorio:** Si la API externa falla, tarda demasiado o devuelve JSON inválido, el backend captura el error de forma controlada y el frontend permite cargar el movimiento manualmente sin romperse.
* **Control de costos:** Rate limiting por usuario (ej. 10 req/min), caché para inputs idénticos y límite de tokens en el prompt.

### Entregable
* Flujo completo: texto libre → propuesta IA → revisión humana → persistencia, con fallback verificado.

---

## Fase 5 — Testing Automatizado (xUnit)

*Objetivo: Asegurar reglas de negocio y seguridad crítica (sin buscar 100% de cobertura).*

### Tests unitarios (lógica de negocio)
* Cálculo correcto de balance y resumen mensual.
* Rechazo de montos `<= 0` o categorías inválidas.
* Detección de posibles duplicados.
* Manejo de fallback cuando el JSON de la IA viene malformado.

### Tests de integración
* Acceso a endpoints protegidos sin token devuelve `401`.
* Crear una transacción válida persiste y actualiza el resumen.
* Intentar modificar/borrar una transacción de otro usuario devuelve `403/404`.
* Llamada al endpoint de IA con input inválido devuelve fallback controlado.

### Entregable
* Suite pasando en verde (`dotnet test`) + captura de pantalla para el `README.md`.

---

## Fase 6 — Deploy y Documentación de Analista (`README.md`)

### Checklist de Deploy
- [ ] Crear base de datos PostgreSQL en **Neon** y obtener connection string.
- [ ] Desplegar backend (.NET 8) en **Railway** (plan Free).
- [ ] Configurar variables de entorno en Railway: connection string de Neon, JWT secret, API key del LLM y dominio permitido de CORS (Vercel).
- [ ] Desplegar frontend en **Vercel** apuntando las llamadas API a la URL de Railway.
- [ ] Aplicar migraciones en producción (`dotnet ef database update` o migración en startup).
- [ ] Verificar `GET /health` respondiendo `200 OK`.
- [ ] Verificar login con usuario demo y datos precargados en producción.
- [ ] Verificar flujo de IA en producción (incluyendo comportamiento de fallback).

### Estructura del `README.md` final
1. Descripción del problema, link en vivo y credenciales del **usuario demo**.
2. Diagrama DER y decisiones técnicas (por qué PostgreSQL, por qué EF Core Migrations, por qué separar extracción de IA de persistencia).
3. Instrucciones para correr el proyecto y los tests en local + captura de tests pasando.
4. Sección **"Cómo usé IA en el desarrollo"**: qué aceleraste, qué validaste manualmente y qué casos borde corregiste.
5. Sección **"Qué queda afuera de esta versión"** (React, TypeScript, Docker, CI/CD, roles complejos).

---

## Resumen de Fases y Tiempos Estimados

| Fase | Entregable Principal | Estimación (tiempo parcial) |
| :--- | :--- | :--- |
| **1** | DER (5 tablas) + 4 reglas de negocio | 1–2 días |
| **2** | Backend core + flujo vertical + seed demo idempotente | 1–2 semanas |
| **3** | Frontend migrado a API + login demo | 3–5 días |
| **4** | IA con validación humana + fallback + control de costos | 3–5 días |
| **5** | Tests unitarios e integración en verde (`dotnet test`) | 3–5 días |
| **6** | Deploy (Vercel + Railway + Neon) + `README.md` | 2–3 días |

**Total estimado:** ~4–6 semanas a tu ritmo.