# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Resumen

AppTiempos es un mini CRM para registrar tiempos: backend en ASP.NET Core Web API con .NET 8, frontend en Blazor WebAssembly y MySQL a través de EF Core (Pomelo). Localmente se orquesta con .NET Aspire. El código, los comentarios, los mensajes de commit y los textos de la interfaz están en español. Los nombres del dominio se mantienen en inglés con la ortografía propia del proyecto (`Requeriment`, no `Requirement`), y el código nuevo debe seguirla.

## Comandos

```bash
# Compilar toda la solución
dotnet build AppTiemposV3.sln

# Levantar todo con Aspire (API + Web)
dotnet run --project AppTiemposV3.AppHost

# Levantar solo la API (Swagger en /swagger en Development; por defecto https://localhost:7260)
dotnet run --project AppTiemposV3.Api

# Levantar solo el frontend (por defecto https://localhost:7026)
dotnet run --project AppTiemposV3.Web

# Migraciones de EF Core (ejecutar desde AppTiemposV3.Api)
dotnet ef migrations add <Nombre>
dotnet ef database update
```

No hay proyectos de tests ni linter configurado.

Efectos secundarios del build:
- **Build de la API**: un target previo al build ejecuta `dotnet run --project AppTiemposV3.Console Files/colors.json`. El proyecto Console genera el catálogo de colores de acento (`Files/colors.json`) que la API expone en `api/generics/colors`. Para cambiar los colores disponibles, editá `AppTiemposV3.Console/Program.cs`, no el JSON.
- **Build del Web**: antes de cada build se ejecutan `npm run tailwind:compile` y `npm run tailwind:build`, así que primero hace falta `npm install` en `AppTiemposV3.Web`. Se usa Tailwind v4: el archivo fuente es `wwwroot/css/app.css` y la salida es `output.css` / `app.min.css`. Usá `npm run tailwind:watch` mientras trabajás en los estilos.

Al arrancar, la API aplica automáticamente las migraciones pendientes (`context.Database.Migrate()`) y crea el usuario admin y los testers iniciales (`Data/DbSeeder.cs`, que lee `Security:AdminEmail` e `InitialTesters` de la configuración).

## Configuración

- La clave de la cadena de conexión es `ConnectionStrings:MySQL`. El `DefaultConnection` que menciona el README está desactualizado.
- La API no arranca si `origins` (la lista de CORS) está vacía. También son obligatorios los datos de JWT (`Jwt:Secret`, `Issuer`, `Audience`), los de SMTP (`Email:*`), `urlFront`, `appName` y `logoUrl`.
- URL de la API en el frontend: en DEBUG está fija en `https://localhost:7260` dentro de `AppTiemposV3.Web/Program.cs`. En Release, el Dockerfile del Web reemplaza con `sed` el placeholder `#API_URL#` (en `Program.cs` y `wwwroot/index.html`) por el build arg `PUBLIC_API_URL`. No hay que modificar ese placeholder.

## Arquitectura

### Proyectos
- **AppTiemposV3.SharedClases**: la capa de contratos compartida por ambos lados. Contiene las interfaces `Contracts/I*Contract<T>`, los DTOs, los enums, las excepciones propias (`BadRequestException`, `NotFoundException`, etc.), los wrappers de respuesta (`DTOs/ServiceResponse`: `GeneralResponse`, `DataResponse<T>`, `DataAResponse<T>`, `Pageable<T>`) y los converters de JSON.
- **AppTiemposV3.Api**: Controllers → Repositories → `AppDbContext`.
- **AppTiemposV3.Web**: Blazor WASM. Las páginas están en `Pages/<Feature>/`, muchas veces con un code-behind `.razor.cs` y una subcarpeta `Components/`.
- **AppTiemposV3.ServiceDefaults / AppHost**: configuración de Aspire y OpenTelemetry.
- **AppTiemposV3.Console**: el generador de colors.json descrito arriba.

### Patrón de contratos compartidos (clave para agregar funcionalidades)
Cada interfaz de una funcionalidad en `SharedClases/Contracts` se implementa **dos veces**:
- En la API, con `Repositories/<X>Repository.cs`, que hace el trabajo real con EF Core y AutoMapper.
- En el Web, con `Services/<X>Service.cs`, que llama a la API mediante el HttpClient con nombre `"API"`.

Ambas implementaciones se registran en el `Program.cs` de cada proyecto contra la misma interfaz. Por eso, un endpoint nuevo suele tocar: un DTO y el contrato en SharedClases, el repositorio, el controller y los mapeos de AutoMapper (`Api/Utilidades/AutoMapperProfiles.cs`) en la API, y el service en el Web. Los métodos del cliente que la interfaz no usa muchas veces quedan como `throw new NotImplementedException()`.

Los controllers son simples: llaman al contrato y devuelven `return Ok(response)`. Los errores se señalan lanzando las excepciones compartidas desde los repositorios. `Middlewares/ExceptionMiddleware` las convierte en códigos de estado y un cuerpo de error en JSON.

### Capa de datos
- Las entidades heredan de `BaseEntity` (`Id` Guid, `CreatedAt`, `ModifiedAt`, `IsDeleted`, `DeletedAt`). Los borrados son **lógicos (soft delete)**: en `AppDbContext.OnModelCreating` se agrega un filtro global sobre `IsDeleted` para cada `BaseEntity`. Usá `IgnoreQueryFilters()` cuando necesites los registros borrados (por ejemplo, para restaurarlos).
- Los nombres de tabla se definen explícitamente en `OnModelCreating`, algunos en español (`usuarios`, `rechazos`, `configuraciones_*`). La tabla de historial de migraciones es `ef_migrations`.
- El DbContext usa `NoTracking` por defecto. Al modificar entidades, hay que adjuntarlas o actualizarlas de forma explícita.
- Identity usa `UserEntity` con `IdentityRole<Guid>`. Los listados paginados genéricos pasan por `IGenericContract.GetAllPaginatedAsync<TEntity, TDto>`.
- En la mayoría de los repositorios, las modificaciones quedan registradas en la auditoría mediante `IAuditHelperService` (se guardan en `AuditEntity`). Las nuevas operaciones de alta, modificación y baja deberían hacer lo mismo.

### Serialización
La API usa Newtonsoft (camelCase, enums como string, nulos ignorados, converters propios de `DateOnly`/`TimeOnly` en `Api/Utilidades`). El Web usa System.Text.Json con sus propios converters (`TimeOnlyJsonConverter`, `FlexibleDoubleConverter`). Al agregar campos `DateOnly`/`TimeOnly`/enum a los DTOs, verificá que se serialicen y deserialicen bien en los dos lados.

### Autenticación
JWT bearer (HMAC-SHA256, sin tolerancia de reloj) con refresh tokens. `Events/CustomJwtEvents` personaliza la validación. En el cliente, `Authentication/CustomAuthenticationProvider` lee el token del local storage y `Handlers/AuthHeaderHandler` lo agrega a cada llamada a la API.

### Tareas en segundo plano (Quartz, `Api/Scheduled`)
Todas las tareas usan la zona horaria de Argentina:
- `ReportScheduled`: todos los días a las 08:00.
- `SendLogsJob`: los lunes a las 00:05.
- `BackupsBDJob`: backup de MySQL cada 5 minutos.

Exportaciones: PDF con QuestPDF y Excel con ClosedXML (`Api/Exports`). Las plantillas de mail son archivos Razor `.cshtml` que se renderizan con RazorLight (`Api/Files/MailTemplates`).

### Particularidades del frontend
- Al arrancar, `Program.cs` inyecta los helpers globales de JS de `wwwroot/js` (`site.js`, `modalHelpers.js`, `dateTimeHelper.js`, etc.). También aplica el tema oscuro y el color de acento guardados en el local storage.
- El estado compartido entre componentes vive en servicios scoped: `LayoutState`, `ActivityStateService` y `ColorService`, además del singleton `NotificationService`.

## Despliegue

Un push a la rama `dev` dispara `.github/workflows/deploy.yml` en un runner propio (self-hosted). Ejecuta `docker compose build web`, luego `api`, y después `docker compose up -d --wait`.
- El contenedor de la API expone `/health`.
- La imagen del Web es un sitio estático servido con nginx (`AppTiemposV3.Web/nginx.conf`).
- Las redes y los volúmenes de Docker son externos y tienen que existir de antemano.
