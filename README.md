# FacturaPro

Sistema web de **ventas y facturación electrónica multi-empresa** para el mercado peruano.
Backend en **.NET 8 con Clean Architecture y CQRS**, frontend en **Angular**, base de datos **SQL Server**.

> Proyecto de portafolio. Genera el XML UBL 2.1 del comprobante, pero no lo firma digitalmente ni lo envía a SUNAT/OSE.

![Dashboard](docs/dashboard.jpg)

## Qué demuestra

| Tema | Implementación |
|---|---|
| **Clean Architecture** | 4 capas (`Domain`, `Application`, `Infrastructure`, `Api`) con dependencias hacia el dominio |
| **CQRS** | Comandos y consultas separados, con un dispatcher propio (`ISender`) que ejecuta validaciones antes del handler |
| **DDD táctico** | Reglas de negocio en las entidades: cálculo de IGV, factura solo a RUC, control de stock, anulación |
| **EF Core 8** | Code First, migraciones, configuraciones Fluent API, índices únicos y concurrencia optimista (`RowVersion`) |
| **Multi-tenant** | Aislamiento por empresa en **dos capas**: filtros globales de EF Core + **Row-Level Security** de SQL Server |
| **Seguridad** | JWT, contraseñas con BCrypt y control de acceso por roles (**RBAC**): Admin, Vendedor, Contador |
| **Facturación SUNAT** | Facturas (F001) y boletas (B001), correlativos por serie, IGV 18 % y XML **UBL 2.1** descargable |
| **API REST** | Swagger con autenticación Bearer, errores estándar **ProblemDetails (RFC 7807)**, paginación y filtros |
| **Frontend** | Angular 22 con componentes standalone, signals, interceptor JWT, guard y carga diferida de rutas |
| **Calidad** | Pruebas unitarias con xUnit + FluentAssertions y CI en GitHub Actions |

## Arquitectura

```mermaid
flowchart LR
    Web[Angular SPA] -->|HTTP + JWT| Api
    subgraph Backend .NET 8
        Api[FacturaPro.Api<br/>Controllers, Auth, ProblemDetails] --> App
        App[FacturaPro.Application<br/>Commands, Queries, Validators] --> Domain[FacturaPro.Domain<br/>Entidades y reglas]
        Infra[FacturaPro.Infrastructure<br/>EF Core, JWT, BCrypt, XML UBL] --> App
        Api --> Infra
    end
    Infra -->|SESSION_CONTEXT TenantId| Db[(SQL Server<br/>Row-Level Security)]
```

### Aislamiento multi-tenant en dos capas

1. **EF Core**: cada entidad con `TenantId` tiene un filtro global (`HasQueryFilter`), así que las consultas solo devuelven datos de la empresa del usuario.
2. **SQL Server**: al abrir cada conexión, `TenantSessionContextInterceptor` guarda el `TenantId` en `SESSION_CONTEXT`. Una política de **Row-Level Security** (migración `AddRowLevelSecurity`) filtra las filas y bloquea inserciones en otra empresa. Si una consulta olvidara el filtro, SQL Server igual no devolvería datos ajenos.

Para comprobarlo en SQL Server, una consulta directa sin contexto no devuelve filas:

```sql
SELECT COUNT(*) FROM Invoices;  -- 0
EXEC sp_set_session_context N'TenantId', '<id-de-la-empresa>';
SELECT COUNT(*) FROM Invoices;  -- solo los comprobantes de esa empresa
```

### Flujo de una emisión

`POST /api/invoices` → `EmitInvoiceValidator` (FluentValidation) → `EmitInvoiceHandler` → `Invoice.Emitir(...)` (calcula IGV por línea, valida RUC y descuenta stock) → `SaveChanges`. El índice único `(TenantId, Serie, Correlativo)` y el `RowVersion` del producto evitan correlativos duplicados o stock negativo ante emisiones simultáneas.

## Cómo ejecutarlo

Requisitos: .NET SDK 8 o superior, Node.js 22 o superior y SQL Server (LocalDB viene con Visual Studio).

```bash
# 1. API (aplica migraciones y carga datos demo al iniciar)
dotnet run --project src/FacturaPro.Api --launch-profile http
#    Swagger: http://localhost:5080/swagger

# 2. Frontend
cd web
npm install
npm start
#    http://localhost:4200
```

La cadena de conexión está en `src/FacturaPro.Api/appsettings.json` (por defecto `(localdb)\MSSQLLocalDB`).

### Usuarios de demostración

Contraseña de todos: `Demo123!`

| Usuario | Rol | Puede |
|---|---|---|
| `admin@andina.pe` | Admin | Todo |
| `ventas@andina.pe` | Vendedor | Emitir comprobantes y registrar clientes |
| `contador@andina.pe` | Contador | Consultar y anular comprobantes |
| `admin@pacifico.pe` | Admin de **otra empresa** | Sirve para comprobar que no ve los datos de Comercial Andina |

### Pruebas

```bash
dotnet test
```

Cubren el cálculo y redondeo del IGV, las reglas de factura y boleta, el control de stock, la anulación, los correlativos, el aislamiento por tenant, el pipeline de validación y la estructura del XML UBL.

## Endpoints principales

| Método | Ruta | Rol |
|---|---|---|
| POST | `/api/auth/login` | Público |
| GET | `/api/dashboard/sales-summary` | Autenticado |
| GET / POST | `/api/products` | GET: todos · POST: Admin |
| GET / POST | `/api/customers` | GET: todos · POST: Admin, Vendedor |
| GET | `/api/invoices?tipo=&desde=&hasta=&page=` | Autenticado |
| POST | `/api/invoices` | Admin, Vendedor |
| GET | `/api/invoices/{id}/xml` | Autenticado |
| POST | `/api/invoices/{id}/void` | Admin, Contador |

## Decisiones técnicas

- **Dispatcher CQRS propio en lugar de MediatR**: MediatR pasó a licencia comercial en la v13. `Sender` resuelve el handler por tipo e incluye el paso de validación en menos de 50 líneas.
- **`IAppDbContext` en Application**: los handlers usan `DbSet` directamente en vez de un repositorio genérico, porque EF Core ya implementa *Unit of Work* y *Repository*.
- **IGV redondeado por línea**: así lo calcula el XML UBL (impuesto por ítem), y el frontend replica la misma regla para que el total mostrado coincida con el emitido.
- **Montos con `decimal(14,2)`** y `MidpointRounding.AwayFromZero`.

## Próximos pasos

- Firma digital del XML y envío a SUNAT o a un OSE.
- Notas de crédito electrónicas en lugar de la anulación simple.
- Refresh tokens y Docker Compose con SQL Server.
