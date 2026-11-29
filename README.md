# LumiereCinema

Aplicación web full-stack para gestión de cartelera cinematográfica, consulta de sesiones y reserva de entradas en tiempo real con control atómico de aforo.

- **Demo en producción (Frontend):** [https://stlumierecinema26.z1.web.core.windows.net](https://stlumierecinema26.z1.web.core.windows.net)
- **Documentación interactiva API (Scalar):** [https://lumiere-cinema-api.azurewebsites.net](https://lumiere-cinema-api.azurewebsites.net)

## Funcionalidades principales

- **Cartelera y búsqueda:** listado de películas con pósteres servidos desde Azure Blob Storage y filtrado por título.
- **Reserva de entradas con control de concurrencia:** selección de sesión, cálculo reactivo de importe, generación de localizador único (`LUM-XXXXXX`) y descuento atómico de plazas para evitar sobreventa.
- **Panel de gestión (`/admin`):** alta de películas con subida directa de imágenes (JPG, PNG, WebP) a Azure Blob Storage y programación de sesiones por sala, fecha y aforo.

## Arquitectura y stack técnico

```text
[ Angular SPA (Signals + Standalone) ]
   Servida en Azure Blob Storage ($web)
                 │
                 │ HTTPS / REST (CORS configurado por entorno)
                 ▼
[ ASP.NET Core Web API (.NET 10) ] ──► [ Azure Key Vault ]
   Desplegada en Azure App Service      (Managed Identity / RBAC)
        │                    │
        ▼                    ▼
[ MongoDB Atlas (M0) ]   [ Azure Blob Storage ]
 (Películas, Sesiones,     (Pósteres con validación MIME)
  Reservas atómicas)
```

| Capa | Tecnología | Decisiones clave |
| :--- | :--- | :--- |
| **Backend** | C#, ASP.NET Core (.NET 10), Scalar | Proyecto Web API limpio sin sobreingeniería; documentación OpenAPI interactiva integrada. |
| **Frontend** | Angular (Standalone, Signals, RxJS) | Estado de interfaz con `signal` y `computed`; orquestación HTTP con `forkJoin` y `switchMap`. |
| **Base de datos** | MongoDB Atlas (Germany West Central) | Actualización condicional atómica (`$gte` + `$inc`) para garantizar consistencia de aforo. |
| **Almacenamiento** | Azure Blob Storage | Subida de pósteres con validación de tipo MIME y hosting de la SPA en modo *Static website*. |
| **Seguridad** | Azure Key Vault + Managed Identity | Cero secretos en código o repositorio; rol RBAC `Key Vault Secrets User` (mínimo privilegio). |

## Decisiones de ingeniería destacadas

1. **Prevención de sobreventa sin bloqueos pesados:** al confirmar una reserva (`POST /api/bookings`), se ejecuta una única operación atómica `UpdateOneAsync` que exige `availableSeats >= quantity` y descuenta las plazas en el mismo paso. Si dos usuarios compiten por las últimas entradas, el segundo recibe `409 Conflict` y la interfaz refresca automáticamente el aforo real.
2. **Gestión de secretos *Zero-Trust*:** `appsettings.json` solo contiene la URI del Key Vault. En desarrollo local se autentica mediante `ChainedTokenCredential` (`VisualStudioCredential` + `AzureCliCredential`) para evitar retardos en cascada; en producción utiliza `ManagedIdentityCredential` con permisos de solo lectura.
3. **Configuración desacoplada por entorno:** tanto las credenciales externas como los orígenes permitidos de CORS (`Cors__AllowedOrigins__0`) se inyectan mediante el sistema unificado de configuración de .NET, permitiendo cambiar de entorno sin recompilar ni tocar código.

## Estructura del repositorio

```text
lumiere-cinema/
├── backend/
│   └── LumiereCinema.API/   # Controladores, modelos y servicios (.NET 10)
└── frontend/
    └── src/app/             # Modelos, CinemaService y pantallas (cartelera, detalle, admin)
```

## Ejecución en local

### Requisitos
- .NET 10 SDK
- Node.js 20+ y Angular CLI
- Sesión iniciada en Azure (`az login` o Visual Studio) con acceso al Key Vault, o secretos configurados mediante `dotnet user-secrets`

### 1. Backend
```bash
cd backend/LumiereCinema.API
dotnet run --launch-profile https
```
Disponible en `https://localhost:7025/scalar`.

### 2. Frontend
```bash
cd frontend
npm install
ng serve
```
Disponible en `http://localhost:4200`.
