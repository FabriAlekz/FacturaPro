# FacturaPro

Sistema web de ventas y facturación electrónica para empresas peruanas. Varias empresas comparten la misma instalación y cada una ve solo sus clientes, productos y comprobantes. El backend está hecho en .NET 8, el frontend en Angular y los datos viven en SQL Server.

![Recorrido animado por FacturaPro](docs/demo.gif)

[Ver el recorrido en MP4](docs/demo.mp4) (27 segundos, sin audio).

> Es un proyecto de portafolio. Genera el XML UBL 2.1 de cada comprobante, pero no lo firma ni lo envía a SUNAT o a un OSE.

## Qué hace

El vendedor elige al cliente, agrega productos y emite el comprobante. Si el cliente tiene RUC, sale una factura de la serie F001; si tiene DNI, una boleta de la serie B001. El IGV se calcula por línea, el stock baja al emitir y cada serie lleva su propio correlativo. Desde la lista de comprobantes se descarga el XML de cualquier venta. Un usuario con rol de contador puede anularla, y entonces el stock vuelve al almacén.

El dashboard muestra las ventas y el IGV del mes, el ticket promedio, los productos con poco stock y los cinco más vendidos.

| Nueva venta | Comprobante emitido |
|---|---|
| ![Pantalla de nueva venta](docs/video/shots/fp-new.png) | ![Detalle de un comprobante](docs/video/shots/fp-invoice-detail.png) |

## Tecnologías

| Parte | Cómo está hecha |
|---|---|
| Arquitectura | Clean Architecture en cuatro proyectos (`Domain`, `Application`, `Infrastructure`, `Api`) con las dependencias apuntando al dominio |
| Casos de uso | CQRS con un despachador propio (`ISender`) que valida cada comando con FluentValidation antes de ejecutarlo |
| Dominio | Las entidades aplican sus reglas: cálculo del IGV, factura solo para clientes con RUC, control de stock y anulación |
| Datos | EF Core 8 code first, migraciones, Fluent API, índices únicos y concurrencia optimista con `RowVersion` |
| Varias empresas | Filtros globales de EF Core y Row-Level Security en SQL Server |
| Seguridad | JWT, contraseñas con BCrypt y permisos por rol: Admin, Vendedor y Contador |
| SUNAT | Facturas y boletas con correlativo por serie, IGV de 18 % y XML UBL 2.1 |
| API | REST con Swagger, errores en formato ProblemDetails (RFC 7807), paginación y filtros |
| Frontend | Angular 22 con componentes standalone, signals, interceptor JWT, guard de rutas y carga diferida |
| Calidad | 13 pruebas con xUnit y FluentAssertions. GitHub Actions compila y prueba cada push |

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

### Cómo se separan las empresas

Hay dos barreras.

1. En EF Core, cada entidad con `TenantId` tiene un filtro global (`HasQueryFilter`). Las consultas de la aplicación solo traen filas de la empresa del usuario que inició sesión.
2. En SQL Server, `TenantSessionContextInterceptor` guarda el `TenantId` en `SESSION_CONTEXT` cada vez que se abre una conexión. Una política de Row-Level Security (migración `AddRowLevelSecurity`) filtra las filas con ese valor y rechaza inserciones que usen el `TenantId` de otra empresa. Si alguien escribe una consulta que se salta el filtro de EF Core, la base de datos sigue sin devolver datos ajenos.

Se puede comprobar desde SQL Server. Sin contexto, la tabla parece vacía:

```sql
SELECT COUNT(*) FROM Invoices;  -- 0
EXEC sp_set_session_context N'TenantId', '<id-de-la-empresa>';
SELECT COUNT(*) FROM Invoices;  -- solo los comprobantes de esa empresa
```

### Qué pasa al emitir un comprobante

`POST /api/invoices` pasa primero por `EmitInvoiceValidator` y luego por `EmitInvoiceHandler`, que llama a `Invoice.Emitir(...)`. Ese método calcula el IGV de cada línea, revisa que una factura tenga un cliente con RUC y descuenta el stock antes de guardar. Si dos vendedores emiten al mismo tiempo, el índice único `(TenantId, Serie, Correlativo)` impide que se repita un número y el `RowVersion` del producto impide vender stock que ya no existe.

## Cómo ejecutarlo

Necesitas .NET SDK 8 o superior, Node.js 22 o superior y SQL Server. LocalDB viene con Visual Studio.

### Con Visual Studio 2022

1. Abre `FacturaPro.sln`.
2. Marca `FacturaPro.Api` como proyecto de inicio y elige el perfil `http`.
3. Pulsa F5. La primera vez se crea la base de datos, se aplican las migraciones y se cargan datos de ejemplo. Swagger queda en `http://localhost:5080/swagger`.

### Desde la terminal

```bash
dotnet run --project src/FacturaPro.Api --launch-profile http
```

En otra terminal, el frontend:

```bash
cd web
npm install
npm start        # http://localhost:4200
```

La cadena de conexión está en `src/FacturaPro.Api/appsettings.json` y por defecto apunta a `(localdb)\MSSQLLocalDB`.

### Usuarios de prueba

Todos usan la contraseña `Demo123!`.

| Usuario | Rol | Puede |
|---|---|---|
| `admin@andina.pe` | Admin | Todo |
| `ventas@andina.pe` | Vendedor | Emitir comprobantes y registrar clientes |
| `contador@andina.pe` | Contador | Consultar y anular comprobantes |
| `admin@pacifico.pe` | Admin de otra empresa | Entrar con él sirve para ver que no aparece nada de Comercial Andina |

### Pruebas

```bash
dotnet test
```

En Visual Studio también se ejecutan desde Prueba > Explorador de pruebas. Revisan el cálculo y redondeo del IGV, las reglas de factura y boleta, el stock, la anulación, los correlativos, la separación entre empresas, la validación de comandos y la estructura del XML.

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

- El despachador CQRS es propio porque MediatR pasó a licencia comercial en la versión 13. `Sender` busca el handler según el tipo del comando y ejecuta la validación antes, en menos de 50 líneas.
- Los handlers usan `IAppDbContext` y sus `DbSet` directamente. EF Core ya hace de repositorio y de unidad de trabajo, así que un repositorio genérico encima solo agregaría código.
- El IGV se redondea por línea porque así lo declara el XML UBL, ítem por ítem. El frontend aplica la misma regla, de modo que el total que ve el vendedor es el que se emite.
- Los montos se guardan como `decimal(14,2)` y se redondean con `MidpointRounding.AwayFromZero`.

## Pendiente

- Firmar el XML y enviarlo a SUNAT o a un OSE.
- Notas de crédito electrónicas en lugar de la anulación simple.
- Refresh tokens y un `docker-compose` con SQL Server.

## Sobre el video

El recorrido animado se genera con código a partir de capturas reales de la aplicación. En `docs/video` están la página que dibuja cada cuadro, el guion de escenas y el script que graba los cuadros con Playwright y arma el MP4 y el GIF con ffmpeg. Las instrucciones para regenerarlo están en [docs/video/README.md](docs/video/README.md).
