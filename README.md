# Sistema Distribuido de Autenticación, Seguridad y Gestión de Usuarios (.NET 10)

## Datos del proyecto

| Campo | Detalle |
|---|---|
| **Estudiante** | Paul Tonato |
| **Asignatura** | Aplicaciones Distribuidas |
| **Paralelo** | Cuarto A Matutino |
| **Institución** | Instituto Superior Tecnológico Cordillera (ISTCO) |
| **Actividad** | Actividad Autónoma 1 (AA01) — Sistema distribuido de autenticación y seguridad |
| **Microservicio 1** | `Auth.Api` (`AuthDB`) |
| **Microservicio 2** | `Usuarios.Api` (`UsuariosDB`) |
| **Microservicio 3** | `Notificaciones.Api` (`NotificacionesDB`) |

---

## Descripción

Proyecto desarrollado para la asignatura **Aplicaciones Distribuidas** del ISTCO. El sistema implementa una arquitectura distribuida basada en **3 microservicios REST independientes** desarrollados con **ASP.NET Core Web API (.NET 10.0)** y **SQL Server**.

Cada microservicio administra su propio dominio de seguridad o negocio con su correspondiente base de datos aislada (`AuthDB`, `UsuariosDB`, `NotificacionesDB`), utilizando identificadores compartidos (`UsuarioId`) sin claves foráneas entre bases de datos y comunicándose entre sí mediante **HTTP/JSON** con `IHttpClientFactory` y autorización interna (`X-Internal-ApiKey`).

---

## Funcionalidades

- **Auth.Api:** Registro seguro con confirmación de contraseña y hash PBKDF2 (`PasswordHasher<UsuarioCredencial>`), inicio de sesión local con bloqueo temporal tras 3 intentos fallidos (`423 Locked`), emisión de JWT firmado (HS256), autenticación externa real con Google OpenID Connect (`Google.Apis.Auth` validando firma, emisor, audiencia, expiración, `email_verified` y relación por `sub`), recuperación de contraseña por correo real con token temporal de un solo uso, cambio de contraseña autenticado, gestión administrativa de roles y estados con protección del último administrador activo, y seeding seguro del Administrador inicial.
- **Usuarios.Api:** Creación y gestión de perfiles personales (`PerfilesUsuarios`), validación independiente de tokens JWT emitidos por `Auth.Api` (firma, emisor, audiencia y expiración) y control de acceso fino por propiedad del recurso y rol (`403 Forbidden` al consultar perfiles ajenos o rutas administrativas).
- **Notificaciones.Api:** Envío real de correos electrónicos mediante SMTP (`MailKit` + Gmail TLS puerto 587), bitácora de auditoría (`HistorialNotificaciones`), sanitización automática para **no almacenar tokens ni contraseñas en la bitácora**, y protección obligatoria mediante `X-Internal-ApiKey`.
- **Tolerancia a Fallos y Seguridad:** Compensación automática en el registro (si `Usuarios.Api` falla o excede el timeout, `Auth.Api` elimina la credencial creada), `Timeout` explícito de 5 segundos en `HttpClient` (`TaskCanceledException` → `503 Service Unavailable`), manejo controlado cuando `Notificaciones.Api` falla (sin divulgar tokens ni errores internos) y secretos almacenados fuera del repositorio mediante **User Secrets**.
- **Interfaz Web Mínima:** Páginas estáticas en `Auth.Api` (`/index.html` y `/reset-password.html`) para el flujo real con Google en navegador, solicitud del enlace de recuperación y apertura del enlace de restablecimiento de contraseña.
- **Pruebas Integradas:** Colección exportada y entorno de Postman sin secretos con los **16 casos de prueba** de la guía.

---

## Arquitectura

```
                        ┌────────────────────────────────────┐
                        │  Cliente / Postman / Navegador Web │
                        └─────────────────┬──────────────────┘
                                          │
         ┌────────────────────────────────┼────────────────────────────────┐
         │                                │                                │
         ▼                                ▼                                ▼
┌──────────────────────┐       ┌──────────────────────┐       ┌──────────────────────┐
│      Auth.Api        │       │    Usuarios.Api      │       │  Notificaciones.Api  │
│  Puerto: 7001 / 5001 │       │  Puerto: 7002 / 5002 │       │  Puerto: 7003 / 5003 │
│                      │       │                      │       │                      │
│ • Registro / Login   │ HTTP  │ • POST /api/Perfiles │       │ • POST /enviar       │
│ • Google OpenID      ├──────▶│ • GET /api/Perfiles/ │       │   (Requiere header   │
│ • Recuperación Clave │ JSON  │   me  (JWT Bearer)   │       │    X-Internal-ApiKey)│
│ • Roles / Estado     │       │ • Control 401 / 403  │       │ • GET /historial     │
│ • HTML (/index.html) ├──────────────────────────────┼──────▶│   (Bitácora segura)  │
└──────────┬───────────┘                              │       └──────────┬───────────┘
           │                                          │                  │
           ▼                                          ▼                  ▼
┌──────────────────────┐                   ┌──────────────────┐ ┌──────────────────┐
│        AuthDB        │                   │    UsuariosDB    │ │ NotificacionesDB │
│ UsuariosCredenciales │                   │ PerfilesUsuarios │ │HistorialNotific. │
└──────────────────────┘                   └──────────────────┘ └──────────────────┘
```

---

## Tecnologías utilizadas

- C# / .NET 10.0
- ASP.NET Core Web API
- Entity Framework Core 10.0
- SQL Server (instancia `TONATO`)
- JWT Bearer (`Microsoft.AspNetCore.Authentication.JwtBearer`)
- Google OpenID Connect (`Google.Apis.Auth`)
- MailKit (`MailKit` / SMTP Gmail)
- `IHttpClientFactory` & .NET User Secrets
- Swagger / Swashbuckle 10
- Postman
- Visual Studio 2022

---

## Entidades y bases de datos

El sistema administra **3 bases de datos independientes** en SQL Server:

**AuthDB**
- `UsuariosCredenciales`: `UsuarioId` (PK), `Email`, `PasswordHash`, `Rol`, `EsCuentaActiva`, `GoogleSubId`, `ResetPasswordToken`, `ResetPasswordTokenExpiracion`, `AccessFailedCount`, `LockoutEnd`, `FechaCreacion`

**UsuariosDB**
- `PerfilesUsuarios`: `PerfilId` (PK), `UsuarioId` (FK lógica UNIQUE), `Nombre`, `Apellido`, `Email`, `Telefono`, `FechaRegistro`

**NotificacionesDB**
- `HistorialNotificaciones`: `NotificacionId` (PK), `Destinatario`, `Asunto`, `Contenido`, `EstadoEnvio`, `FechaEnvio`

---

## Estructura del repositorio

```
DIST-4AM-B1-AA01-SeguridadDistribuida-TonatoPaul/
│
├── Auth.Api/
│   └── Auth.Api/                         ← Proyecto ASP.NET Core Web API (Auth)
│       ├── Controllers/
│       ├── Data/
│       ├── DTOs/
│       ├── Models/
│       ├── wwwroot/
│       │   ├── index.html                ← Botón Google OpenID + Solicitar enlace de recuperación
│       │   └── reset-password.html       ← Formulario para abrir enlace ?token=...
│       └── appsettings.json              ← Configuración sin secretos
│
├── Usuarios.Api/
│   └── Usuarios.Api/                     ← Proyecto ASP.NET Core Web API (Perfiles)
│       ├── Controllers/
│       ├── Data/
│       ├── DTOs/
│       ├── Models/
│       └── appsettings.json              ← Configuración sin secretos
│
├── Notificaciones.Api/
│   └── Notificaciones.Api/               ← Proyecto ASP.NET Core Web API (SMTP)
│       ├── Controllers/
│       ├── Data/
│       ├── DTOs/
│       ├── Models/
│       ├── Services/
│       └── appsettings.json              ← Configuración sin secretos
│
├── AA01_SeguridadDistribuida.postman_collection.json
├── AA01_Environment.postman_environment.json
├── script_creacion_bases_datos.sql
├── INFORME_USO_IA.md
├── README.md
└── .gitignore
```

---

## Requisitos previos

- Visual Studio 2022 (con carga de trabajo **ASP.NET y desarrollo web**)
- **.NET 10.0 SDK**
- SQL Server (Local, Express o Developer edition)
- SQL Server Management Studio (SSMS)
- Postman (versión desktop)

---

## 1. Crear las bases de datos

1. Abrir **SQL Server Management Studio (SSMS)** y conectarse a la instancia de SQL Server (por defecto `TONATO`).
2. Abrir y ejecutar el script ubicado en la raíz: `script_creacion_bases_datos.sql`.

El script creará automáticamente:
- `AuthDB` (`UsuariosCredenciales`)
- `UsuariosDB` (`PerfilesUsuarios`)
- `NotificacionesDB` (`HistorialNotificaciones`)

---

## 2. Configurar cadenas de conexión

Verificar el archivo `appsettings.json` en cada proyecto y ajustar `Server=TONATO` si tu instancia de SQL Server tiene otro nombre:

- **Auth.Api / appsettings.json:** `"Server=TONATO;Database=AuthDB;Trusted_Connection=True;TrustServerCertificate=True;"`
- **Usuarios.Api / appsettings.json:** `"Server=TONATO;Database=UsuariosDB;Trusted_Connection=True;TrustServerCertificate=True;"`
- **Notificaciones.Api / appsettings.json:** `"Server=TONATO;Database=NotificacionesDB;Trusted_Connection=True;TrustServerCertificate=True;"`

---

## 3. Configurar secretos en User Secrets (Obligatorio antes de ejecutar)

Por seguridad (y para no subir claves JWT, contraseñas SMTP ni API keys a GitHub), los secretos se configuran localmente con **.NET User Secrets** (`UserSecretsId` ya incluido en los 3 `.csproj`).

Ejecutar desde la raíz del repositorio en PowerShell (reemplazando por tus valores locales / clave de aplicación de Gmail):

```powershell
# 1. Auth.Api
dotnet user-secrets set "Jwt:Key" "REEMPLAZAR_CLAVE_JWT_SEGURA_MINIMO_32_CARACTERES" --project "Auth.Api\Auth.Api\Auth.Api.csproj"
dotnet user-secrets set "InternalApiKey" "REEMPLAZAR_API_KEY_INTERNA" --project "Auth.Api\Auth.Api\Auth.Api.csproj"
dotnet user-secrets set "AdminInicial:Password" "REEMPLAZAR_CLAVE_ADMIN" --project "Auth.Api\Auth.Api\Auth.Api.csproj"

# 2. Usuarios.Api (debe usar exactamente la misma Jwt:Key que Auth.Api)
dotnet user-secrets set "Jwt:Key" "REEMPLAZAR_CLAVE_JWT_SEGURA_MINIMO_32_CARACTERES" --project "Usuarios.Api\Usuarios.Api\Usuarios.Api.csproj"

# 3. Notificaciones.Api (misma InternalApiKey + cuenta Gmail y App Password de 16 caracteres)
dotnet user-secrets set "InternalApiKey" "REEMPLAZAR_API_KEY_INTERNA" --project "Notificaciones.Api\Notificaciones.Api\Notificaciones.Api.csproj"
dotnet user-secrets set "Smtp:User" "tu.correo@gmail.com" --project "Notificaciones.Api\Notificaciones.Api\Notificaciones.Api.csproj"
dotnet user-secrets set "Smtp:SenderEmail" "tu.correo@gmail.com" --project "Notificaciones.Api\Notificaciones.Api\Notificaciones.Api.csproj"
dotnet user-secrets set "Smtp:Pass" "tu_contrasena_de_aplicacion_gmail" --project "Notificaciones.Api\Notificaciones.Api\Notificaciones.Api.csproj"
```

> **Google OpenID Connect (Caso 7):** Crear un Client ID de Aplicación Web en [Google Cloud Console](https://console.cloud.google.com) con orígenes JavaScript autorizados `https://localhost:7001` y `http://localhost:5001`, y colocar el Client ID en `Auth.Api/appsettings.json` (`Google:ClientId`) y `Auth.Api/wwwroot/index.html` (`data-client_id`).

---

## 4. Ejecución de los microservicios

Cada proyecto es independiente (no existe `.sln` global). Ejecutar los 3 en paralelo con el perfil **`https`** desde 3 instancias de Visual Studio 2022 o 3 terminales PowerShell:

| Microservicio | Comando / Proyecto | Endpoint base / Swagger / Web |
|---|---|---|
| Autenticación | `cd "Auth.Api\Auth.Api"; dotnet run --launch-profile https` | `https://localhost:7001/swagger` y Web HTML: `https://localhost:7001/` |
| Usuarios | `cd "Usuarios.Api\Usuarios.Api"; dotnet run --launch-profile https` | `https://localhost:7002/swagger` |
| Notificaciones | `cd "Notificaciones.Api\Notificaciones.Api"; dotnet run --launch-profile https` | `https://localhost:7003/swagger` |

---

## 5. Importar ambos archivos en Postman

1. Abrir **Postman** → botón **Import**.
2. Importar el **Entorno**: `AA01_Environment.postman_environment.json`.
3. Importar la **Colección**: `AA01_SeguridadDistribuida.postman_collection.json`.
4. Seleccionar arriba a la derecha el entorno **`AA01 - Local Environment`**.
5. *(Solo para probar correo real en Caso 9)*: cambiar `emailRecuperacionReal` por un correo real registrado en `AuthDB` (por ejemplo, el correo con el que ingresaste en Google en el Caso 7) para recibir el enlace de restablecimiento en tu bandeja de entrada.
6. Antes de subir cambios a GitHub, verificar que `tokenAdmin`, `tokenCliente` y `resetToken` estén vacíos en el JSON exportado.

---

## 6. Guía de pruebas (16 casos)

Ejecutar las carpetas en orden:

1. **Carpeta `01 - Registro y Login`:**
   - **Caso 01:** `POST /api/Auth/registro` con correo dinámico único, `password` y `confirmPassword` → `200 OK`, crea usuario en `AuthDB` y perfil en `UsuariosDB` (y envía correo de bienvenida).
   - **Caso 02 / 02b:** Correo duplicado y confirmación de contraseña distinta → `400 Bad Request`.
   - **Caso 03a / 03b:** Login Cliente (`cliente.prueba@distribuida.com` / `Cliente123*Seguro`) y Login Admin (`admin@distribuida.com` / `AdminPassword123*`) → `200 OK` con JWT; guarda automáticamente `tokenCliente`, `tokenAdmin` y `clienteId`.
   - **Caso 03c / 03d:** Contraseña errónea (`401 Unauthorized`) y prueba automática de **3 intentos fallidos consecutivos** sobre una cuenta temporal → **`423 Locked`** (bloqueo temporal de 5 minutos sin bloquear `cliente.prueba`).
2. **Carpeta `02 - Perfiles y Autorización`:**
   - **Caso 04 / 04b / 04c:** `GET /api/Perfiles/me` en `Usuarios.Api` → `401 Unauthorized` sin token o con JWT inválido / `200 OK` con `{{tokenCliente}}`.
   - **Caso 04d:** `PUT /api/Perfiles/{{clienteId}}` → `200 OK` actualiza el propio perfil del usuario autenticado.
   - **Caso 05 / 05b / 05c:** Cliente intenta ver o editar perfil ajeno o acceder a ruta de Admin → `403 Forbidden`.
3. **Carpeta `03 - Administración de Cuentas`:**
   - **Caso 06a–06f:** Admin lista usuarios, deshabilita cuenta (`false`), comprueba `403 Forbidden` al intentar login, reactiva (`true`), cambia rol (`"Administrador"` / `"Cliente"`). *(Incluye Pre-request automático para obtener `tokenAdmin` y `clienteId` si entras directo a esta carpeta).*
4. **Carpeta `04 - Google OAuth e Invalidez`:**
   - **Caso 07 (Navegador):** Abrir `https://localhost:7001/`, pulsar **"Acceder con Google"** y verificar que `Auth.Api` valida firma/audiencia/`email_verified`, vincula por `sub` y emite JWT local con rol `Cliente`.
   - **Caso 08 (Postman):** `POST /api/Auth/google` con token falso → `400 Bad Request`.
5. **Carpeta `05 - Recuperación de Contraseña`:**
   - **Caso 09:** `POST /api/Auth/solicitar-recuperacion` con `{{emailRecuperacionReal}}` → `200 OK` genérico sin exponer el token; `Notificaciones.Api` envía el **correo real por SMTP Gmail** con el enlace `https://localhost:7001/reset-password.html?token=...` y registra el envío en `HistorialNotificaciones` con el token censurado.
   - **Caso 10 / 10b:** Abrir el enlace recibido en el correo en el navegador (`reset-password.html?token=...`) **o** pegar el token del correo en `{{resetToken}}` en Postman → `POST /api/Auth/restablecer-password` (`200 OK`), luego **Caso 10b** inicia sesión con la nueva contraseña (`NuevaClaveSegura2026*`).
   - **Caso 11:** Token alterado, vencido o reutilizado → `400 Bad Request`.
6. **Carpeta `06 - Tolerancia a Fallos y Red`:**
   - **Caso 12:** Detener `Usuarios.Api` y registrar → `503 Service Unavailable`, credencial eliminada por compensación en `AuthDB`.
   - **Caso 13:** Detener `Notificaciones.Api` y solicitar recuperación → `200 OK` genérico sin divulgar token ni enlace.
   - **Caso 14:** `Usuarios.Api` (en `Development`) simula una latencia de 7s para `timeout.test@distribuida.com`, superando el `Timeout = 5s` de `HttpClient` (`TaskCanceledException` manejada con compensación → `503 Service Unavailable`).
7. **Carpeta `07 - Seguridad Interna y Cambio de Clave`:**
   - **Caso 15a / 15b / 15c / 15d:** `POST /api/Notificaciones/enviar` sin `X-Internal-ApiKey` → `401 Unauthorized`; con clave inválida → `403 Forbidden`; con `{{apiKeyNotificaciones}}` válida → `200 OK`; `GET /api/Notificaciones/historial` → `200 OK` verificando que los tokens estén censurados (`[TOKEN_PROTEGIDO]`).
   - **Caso 16a / 16b / 16c:** `POST /api/Auth/cambiar-password` con clave actual incorrecta → `400 Bad Request` sin modificar hash; con clave actual correcta → `200 OK`; y **Caso 16c** restaura la contraseña original para dejar lista la cuenta para futuras ejecuciones.

---

## Autor

- **Estudiante:** Paul Tonato
- **Asignatura:** Aplicaciones Distribuidas
- **Paralelo:** 4to A Matutino
- **Institución:** Instituto Superior Tecnológico Cordillera (ISTCO)
