# ⏱️ AppTiempos - Mini CRM de Tiempos

Este proyecto es un mini CRM desarrollado con **.NET 8**, utilizando **Blazor WebAssembly** para el frontend y **ASP.NET Core Web API** para el backend. Su objetivo es ayudarte a **gestionar y controlar el tiempo dedicado a requerimientos y actividades** de forma simple y eficiente.

## 🛠️ Tecnologías utilizadas

- [.NET 8](https://dotnet.microsoft.com/) y [.NET Aspire](https://learn.microsoft.com/en-us/dotnet/aspire/) (orquestación local)
- [Blazor WebAssembly](https://learn.microsoft.com/en-us/aspnet/core/blazor/) + [Tailwind CSS v4](https://tailwindcss.com/)
- [ASP.NET Core Web API](https://learn.microsoft.com/en-us/aspnet/core/web-api/)
- [Entity Framework Core](https://learn.microsoft.com/en-us/ef/core/) con [Pomelo](https://github.com/PomeloFoundation/Pomelo.EntityFrameworkCore.MySql) sobre [MySQL](https://www.mysql.com/)
- [Quartz.NET](https://www.quartz-scheduler.net/) (tareas programadas)
- [QuestPDF](https://www.questpdf.com/) y [ClosedXML](https://github.com/ClosedXML/ClosedXML) (exportaciones PDF / Excel)
- [RazorLight](https://github.com/toddams/RazorLight) (plantillas de mail)
- [Serilog](https://serilog.net/) (logging)
- [Swagger](https://swagger.io/) (para testing del API)

## 📂 Estructura del proyecto

```
AppTiempos/
├── AppTiempos.Api                   # Web API (Backend)
├── AppTiempos.AppHost               # Orquestación con Aspire
├── AppTiempos.Console               # Genera el catálogo de colores (Files/colors.json) en el build de la API
├── AppTiempos.ServiceDefaults       # Configuración compartida de Aspire / OpenTelemetry
├── AppTiempos.SharedClases          # Contratos, DTOs y modelos compartidos entre cliente y servidor
├── AppTiempos.Web                   # Blazor WebAssembly (Frontend)
├── docker-compose.yml
└── README.md
```

## 🚀 Funcionalidades

- Registro, autenticación (JWT + refresh tokens) e invitación de usuarios por mail
- Gestión de requerimientos y sus actividades, con registro de tiempos y conteo de minutos
- Registro de rechazos y gestión de testers
- Documentos adjuntos
- Reporte diario por mail y envío semanal de logs
- Exportación a PDF y Excel, e importación de datos desde Excel
- Backups automáticos de MySQL, descarga y restauración
- Auditoría de altas, modificaciones y bajas
- Tema oscuro y color de acento configurable
- API REST documentada con Swagger

## 📋 Requisitos previos

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Node.js](https://nodejs.org/) y npm (el build del frontend compila Tailwind)
- Un servidor MySQL
- Herramienta de EF Core (opcional, para manejar migraciones): `dotnet tool install --global dotnet-ef`

## ⚙️ Configuración y ejecución

### 1. Clonar el repositorio

```bash
git clone https://github.com/FabrizioFerroni/AppTiempos.git
cd AppTiempos
```

### 2. Instalar dependencias del frontend

Antes de cada build, el proyecto Web ejecuta `npm run tailwind:compile` y `npm run tailwind:build`, así que hace falta instalar las dependencias una vez:

```bash
cd AppTiempos.Web
npm install
```

> Mientras trabajás en los estilos podés usar `npm run tailwind:watch`.

### 3. Configurar la base de datos y archivo de configuración

Crear una base de datos MySQL (por ejemplo `minicrm_db`) y agregar la cadena de conexión en el archivo `appsettings.json` dentro de `AppTiempos.Api`:

```json
"ConnectionStrings": {
  "MySQL": "server=localhost/ip;port=3306;database=minicrm_db;user=tu_user;password=tu_clave"
}
```

Además, también en el archivo `appsettings.json` se configuran los demás parámetros de la API:

```json
"Serilog": {
    "MinimumLevel": {
        "Default": "Information",
        "Override": {
            "Quartz": "Warning",
            "Microsoft": "Warning"
        }
    }
},
"AllowedHosts": "*",
"Jwt": {
    "Secret": "tu-clave-super-secreta",
    "SecretRefresh": "tu-clave-super-secreta",
    "Issuer": "url del back",
    "Audience": "url del front"
},
"appName": "nombre de app",
"urlFront": "url de front",
"emailSoporte": "email soporte",
"logoUrl": "url de una imagen de logo corporativo para las plantillas de mail",
"origins": [ "url para los cors" ],
"Email": {
    "Secret": "tu-clave-super-secreta",
    "RefreshTokenTTL": 2,
    "EmailFrom": "nombre que quieres que salga en el envio de mail",
    "SmtpHost": "smtp servidor de correo",
    "SmtpPort": 587,
    "SmtpUser": "username correo",
    "SmtpPass": "password correo",
    "AdminEmail": "correo que recibe el envío semanal de logs"
},
"Security": {
    "AdminEmail": "correo del usuario administrador inicial",
    "AdminPassword": "contraseña del usuario administrador inicial"
},
"InitialTesters": "Tester 1, Tester 2"
```

Notas sobre la configuración:

- **Obligatorios**: `ConnectionStrings:MySQL`, `Jwt:*`, `Email:*`, `urlFront`, `appName`, `logoUrl` y `origins`. La API **no arranca** si la lista `origins` (CORS) está vacía.
- **`Security:AdminEmail` / `Security:AdminPassword`**: al arrancar, la API crea el usuario administrador con estos datos. Si faltan, no se crea.
- **`InitialTesters`** (opcional): nombres separados por coma que se cargan como testers iniciales.
- `Email:AdminEmail` (destinatario de los logs semanales) y `Security:AdminEmail` (usuario admin) son configuraciones distintas.
- Para no commitear secretos, podés usar `dotnet user-secrets` o variables de entorno (por ejemplo `Security__AdminEmail`, `Jwt__Secret`).

### 4. Migraciones

La API aplica automáticamente las migraciones pendientes al arrancar, así que no hace falta ejecutarlas a mano. Si querés hacerlo igual, o crear una nueva:

```bash
cd AppTiempos.Api
dotnet ef database update
dotnet ef migrations add <Nombre>
```

### 5. Levantar el proyecto

Para ejecutar toda la solución usando Aspire:

```bash
dotnet run --project AppTiempos.AppHost
```

Esto levantará tanto el frontend Blazor como el backend WebAPI y otros servicios configurados.

> Si solo querés ejecutar el backend (por defecto en `https://localhost:7260`, con Swagger en `/swagger` en Development):
>
> ```bash
> dotnet run --project AppTiempos.Api
> ```

> Si solo querés ejecutar el frontend (por defecto en `https://localhost:7026`):
>
> ```bash
> dotnet run --project AppTiempos.Web
> ```

En modo DEBUG, el frontend apunta a la API en `https://localhost:7260` (definido en `AppTiempos.Web/Program.cs`).

## 🐳 Despliegue

Un push a la rama `dev` dispara el workflow `.github/workflows/deploy.yml` en un runner propio (self-hosted), que ejecuta:

```bash
docker compose build web
docker compose build api
docker compose up -d --wait
```

- La imagen del Web es un sitio estático servido con nginx. En el build, el argumento `PUBLIC_API_URL` reemplaza el placeholder `#API_URL#` con la URL pública de la API.
- El contenedor de la API expone un healthcheck en `/health`.
- Las redes y los volúmenes de Docker son externos y tienen que existir de antemano.

## 📌 Notas

- Este proyecto está pensado como base para futuras ampliaciones, como integración con calendarios, etc.

## 📄 Licencia

Este proyecto está bajo la licencia [MIT](LICENSE).
