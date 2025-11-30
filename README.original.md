# Psikora Backend

[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4)](https://dotnet.microsoft.com/)
[![PostgreSQL](https://img.shields.io/badge/PostgreSQL-15+-336791)](https://www.postgresql.org/)
[![Docker](https://img.shields.io/badge/Docker-Compose-2496ED)](https://www.docker.com/)
[![License](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)

API RESTful construida con .NET 8 siguiendo principios de Clean Architecture, Domain-Driven Design (DDD) y CQRS, diseñada para proporcionar un sistema robusto de autenticación y gestión de usuarios con características empresariales avanzadas.

## 📋 Tabla de Contenidos

- [Características Principales](#-características-principales)
- [Arquitectura](#-arquitectura)
- [Stack Tecnológico](#-stack-tecnológico)
- [Instalación y Configuración](#-instalación-y-configuración)
- [Sistema de Autenticación](#-sistema-de-autenticación)
- [Roles y Permisos (RBAC)](#-roles-y-permisos-rbac)
- [Autenticación Social (OAuth)](#-autenticación-social-oauth)
- [Gestión de Sesiones](#-gestión-de-sesiones)
- [Rate Limiting y Seguridad](#-rate-limiting-y-seguridad)
- [Eventos de Dominio](#-eventos-de-dominio)
- [API Endpoints](#-api-endpoints)
- [Patrones y Prácticas](#-patrones-y-prácticas)
- [Testing](#-testing)
- [Desarrollo](#-desarrollo)

## ✨ Características Principales

### 🔐 Autenticación Completa

- ✅ **Registro y Login** con validación exhaustiva
- ✅ **JWT Authentication** con access y refresh tokens
- ✅ **Two-Factor Authentication (2FA)** TOTP con Google Authenticator
- ✅ **Recovery Codes** para 2FA (10 códigos únicos)
- ✅ **Email Confirmation** con tokens temporales
- ✅ **Password Recovery** con flujo seguro de reset
- ✅ **Session Management** con tracking de dispositivos
- ✅ **Multi-Device Support** con gestión independiente de sesiones

### 👥 Sistema de Roles y Permisos (RBAC)

- ✅ **Asignación de Roles** con tracking de auditoría
- ✅ **Permisos Granulares** por categorías
- ✅ **Roles de Sistema** protegidos contra modificación
- ✅ **Permisos Efectivos** (directos + heredados de roles)
- ✅ **Revocación de Roles/Permisos** con historial
- ✅ **Validación Temporal** de roles y permisos

### 🌐 Autenticación Social (OAuth)

- ✅ **Google OAuth** integrado
- ✅ **Login Social** con creación automática de cuenta
- ✅ **Account Linking** - vincular múltiples proveedores
- ✅ **Account Unlinking** con validación de seguridad
- ✅ **Protección contra orphan accounts** (mínimo 1 método de auth)

### 📱 Gestión de Sesiones Avanzada

- ✅ **Device Tracking** (tipo, OS, navegador)
- ✅ **IP Tracking** y geolocalización
- ✅ **Session History** con auditoría completa
- ✅ **Revocación Individual** de sesiones
- ✅ **Revocación Masiva** ("cerrar todas las sesiones")
- ✅ **Detección de Inactividad** con limpieza automática

### 🛡️ Seguridad y Protección

- ✅ **Rate Limiting** con 3 algoritmos (Fixed Window, Sliding Window, Token Bucket)
- ✅ **Account Lockout Progresivo** (3/5/7/10+ intentos)
- ✅ **User Enumeration Prevention** en todos los endpoints críticos
- ✅ **Password Hashing** con BCrypt
- ✅ **Token Rotation** automática en refresh
- ✅ **HTTPS/TLS** enforcement en producción

### 🔔 Sistema de Eventos

- ✅ **13 Domain Events** implementados
- ✅ **Dispatching Automático** post-transacción
- ✅ **Event Handlers** para side effects
- ✅ **Email Notifications** automáticas
- ✅ **Analytics Integration** ready

### 🧪 Testing Exhaustivo

- ✅ **668 Unit Tests** pasando (100%)
- ✅ **Domain Layer**: 603 tests
- ✅ **Application Layer**: 65 tests
- ✅ **TDD** approach con cobertura completa

## 🏗 Arquitectura

El proyecto implementa **Clean Architecture** con DDD y CQRS:

```
┌─────────────────────────────────────────────────────────────┐
│                      Presentation Layer                      │
│  ┌────────────────────────────────────────────────────────┐ │
│  │  Controllers │ Middleware │ Extensions │ Program.cs   │ │
│  └────────────────────────────────────────────────────────┘ │
└───────────────────────────┬─────────────────────────────────┘
                            │
┌───────────────────────────▼─────────────────────────────────┐
│                     Application Layer                        │
│  ┌────────────────────────────────────────────────────────┐ │
│  │  Commands │ Queries │ Handlers │ Validators │ DTOs   │ │
│  │  Events Handlers │ Specifications │ Services          │ │
│  └────────────────────────────────────────────────────────┘ │
└───────────────────────────┬─────────────────────────────────┘
                            │
┌───────────────────────────▼─────────────────────────────────┐
│                    Infrastructure Layer                      │
│  ┌────────────────────────────────────────────────────────┐ │
│  │  Persistence │ Authentication │ Email │ External APIs │ │
│  │  Repositories │ EF Core │ Services │ DomainEvents    │ │
│  └────────────────────────────────────────────────────────┘ │
└───────────────────────────┬─────────────────────────────────┘
                            │
┌───────────────────────────▼─────────────────────────────────┐
│                       Domain Layer (Core)                    │
│  ┌────────────────────────────────────────────────────────┐ │
│  │  Entities │ Value Objects │ Domain Services           │ │
│  │  Aggregates │ Specifications │ Domain Events          │ │
│  │  Business Rules │ Invariants │ Errors                 │ │
│  └────────────────────────────────────────────────────────┘ │
└─────────────────────────────────────────────────────────────┘
```

### Principios SOLID y Clean Architecture

- ✅ **Single Responsibility** - Una clase, una responsabilidad
- ✅ **Open/Closed** - Abierto para extensión, cerrado para modificación
- ✅ **Liskov Substitution** - Sustitución de implementaciones
- ✅ **Interface Segregation** - Interfaces específicas y cohesivas
- ✅ **Dependency Inversion** - Dependencias hacia abstracciones

## 🛠 Stack Tecnológico

### Backend Core

| Tecnología | Versión | Propósito |
|------------|---------|-----------|
| .NET | 8.0 | Framework principal |
| ASP.NET Core | 8.0 | Web API framework |
| C# | 12.0 | Lenguaje de programación |
| Entity Framework Core | 8.0.15 | ORM para PostgreSQL |
| PostgreSQL | 15+ | Base de datos relacional |

### Autenticación y Seguridad

| Tecnología | Versión | Propósito |
|------------|---------|-----------|
| JWT Bearer | 8.0.15 | Autenticación basada en tokens |
| OTP.NET | 1.4.0 | Two-factor authentication (TOTP) |
| BCrypt.Net | 0.1.0 | Password hashing seguro |
| Google.Apis.Auth | Latest | Google OAuth integration |

### Validación y Calidad

| Tecnología | Versión | Propósito |
|------------|---------|-----------|
| FluentValidation | 11.11.0 | Validación de entrada |
| xUnit | Latest | Testing framework |
| Moq | Latest | Mocking framework |
| FluentAssertions | Latest | Assertions más legibles |

### Infraestructura

| Tecnología | Versión | Propósito |
|------------|---------|-----------|
| Serilog | 4.2.0 | Logging estructurado |
| Seq | Latest | Log aggregation |
| Scrutor | 4.2.2 | Assembly scanning para DI |
| MailKit | 4.9.0 | Servicio de email SMTP |
| Docker | Latest | Containerización |

### Frontend

| Tecnología | Propósito |
|------------|-----------|
| Angular | Framework SPA |
| TypeScript | Lenguaje de programación |

## 🚀 Instalación y Configuración

### Requisitos Previos

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Docker Desktop](https://www.docker.com/products/docker-desktop)
- [PostgreSQL](https://www.postgresql.org/download/) (opcional, incluido en Docker)
- [Node.js & npm](https://nodejs.org/) (para el frontend Angular)

### Pasos de Instalación

#### 1. Clonar el Repositorio

```bash
git clone https://github.com/your-org/psikora-backend.git
cd psikora-backend
```

#### 2. Configurar Variables de Entorno

Edita `src/Presentation/PsikoraApi/appsettings.Development.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=psikora_api_db;Port=5432;Database=PsikoraDev;Username=admin;Password=Pruebas123$"
  },
  "JwtSettings": {
    "SecretKey": "tu-clave-secreta-super-segura-aqui",
    "Issuer": "psikora_api",
    "Audience": "psikora_api_users",
    "AccessTokenExpirationMinutes": 5,
    "RefreshTokenExpirationDays": 7,
    "ConfirmEmailTokenExpirationMinutes": 15,
    "ResetPasswordTokenExpirationMinutes": 10
  },
  "EmailSettings": {
    "Host": "mailpit",
    "Port": 1025,
    "SenderEmail": "no-reply@psikora.com",
    "SenderName": "Psikora",
    "UseSsl": false
  },
  "GoogleAuth": {
    "ClientId": "tu-google-client-id.apps.googleusercontent.com",
    "ClientSecret": "tu-google-client-secret"
  },
  "RateLimiting": {
    "Enabled": true
  }
}
```

#### 3. Levantar Servicios con Docker

```bash
docker compose up -d
```

**Servicios iniciados:**
- 🌐 **API** - http://localhost:8000
- 🎨 **Frontend Angular** - http://localhost:4200
- 🗄️ **PostgreSQL** - localhost:5432
- 📧 **Mailpit UI** - http://localhost:8025
- 📊 **Seq Logs** - http://localhost:5341

#### 4. Aplicar Migraciones

**Windows:**
```bash
migrate-dev.bat
```

**Linux/Mac:**
```bash
./migrate-dev.sh
```

**O manualmente:**
```bash
dotnet ef database update --project src/Infrastructure --startup-project src/Presentation/PsikoraApi
```

#### 5. Verificar Instalación

```bash
# Verificar que la API responde
curl http://localhost:8000/health

# Ver documentación Swagger
# Abre http://localhost:8000/swagger en tu navegador
```

## 🔐 Sistema de Autenticación

### Flujo de Autenticación Completo

```mermaid
sequenceDiagram
    participant User
    participant API
    participant Domain
    participant DB
    participant Email
    participant 2FA

    User->>API: POST /api/auth/register
    API->>Domain: RegisterUserCommand
    Domain->>Domain: Validate & Hash Password
    Domain->>DB: Save User (EmailConfirmed=false)
    Domain->>Domain: Raise UserRegisteredEvent
    Domain->>Email: Send Confirmation Email
    API->>User: 200 OK (UserId)

    User->>Email: Click Confirmation Link
    User->>API: POST /api/auth/confirm-email
    API->>Domain: ConfirmEmailCommand
    Domain->>DB: Set EmailConfirmed=true
    Domain->>Domain: Raise UserEmailConfirmedEvent
    API->>User: 204 No Content

    User->>API: POST /api/auth/login
    API->>Domain: LoginUserCommand
    Domain->>Domain: Validate Credentials
    alt 2FA Enabled
        Domain->>2FA: Validate TOTP Code
        2FA-->>Domain: Valid/Invalid
    end
    Domain->>DB: Create RefreshToken + Session
    Domain->>Domain: Generate JWT
    API->>User: 200 OK (AccessToken, RefreshToken)

    loop Token Refresh
        User->>API: POST /api/auth/refresh
        API->>Domain: RefreshTokenCommand
        Domain->>DB: Validate & Rotate Token
        Domain->>Domain: Generate New JWT
        API->>User: 200 OK (New Tokens)
    end

    User->>API: POST /api/auth/logout
    API->>Domain: LogoutCommand
    Domain->>DB: Revoke RefreshToken
    API->>User: 204 No Content
```

### Endpoints de Autenticación Básica

#### 1. Registro de Usuario

**POST** `/api/auth/register`

**Request:**
```json
{
  "firstName": "John",
  "lastName": "Doe",
  "userName": "johndoe",
  "email": "john@example.com",
  "password": "SecurePass123!"
}
```

**Response:** `200 OK`
```json
{
  "value": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

**Validaciones:**
- ✅ Email válido (formato RFC 5322) y único
- ✅ Username único (3-30 caracteres, alfanumérico)
- ✅ Password seguro (mín. 8 caracteres, mayúscula, minúscula, número, carácter especial)
- ✅ Nombres no vacíos (1-100 caracteres)

**Eventos Disparados:**
- `UserRegisteredDomainEvent` → Envía email de confirmación automáticamente

---

#### 2. Confirmación de Email

**POST** `/api/auth/confirm-email`

**Request:**
```json
{
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "token": "AQAAAAIAAACEAAAAECqr..."
}
```

**Response:** `204 No Content`

**Validaciones:**
- Token válido y no expirado (15 minutos)
- Usuario existe y email no confirmado previamente
- Token de un solo uso

**Eventos Disparados:**
- `UserEmailConfirmedDomainEvent` → Logging para analytics

---

#### 3. Reenvío de Confirmación

**POST** `/api/auth/resend-confirmation`

**Request:**
```json
{
  "email": "john@example.com"
}
```

**Response:** `204 No Content` (siempre, incluso si el email no existe)

**Protecciones:**
- ⚠️ **User Enumeration Prevention** - Respuesta idéntica exista o no el usuario
- ⚠️ **Rate Limiting** - 3 intentos por hora

---

#### 4. Login

**POST** `/api/auth/login`

**Request:**
```json
{
  "emailOrUsername": "john@example.com",
  "password": "SecurePass123!",
  "twoFactorCode": "123456",           // Requerido si 2FA está habilitado
  "deviceInfo": {
    "deviceType": "Desktop",
    "os": "Windows 11",
    "browser": "Chrome 120",
    "userAgent": "Mozilla/5.0..."
  },
  "sessionMetadata": {
    "ipAddress": "192.168.1.1",
    "location": "Madrid, Spain"
  }
}
```

**Response:** `200 OK`
```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "expiresIn": 300,
  "tokenType": "Bearer"
}
```

**Validaciones:**
- ✅ Usuario existe y está activo
- ✅ Email confirmado
- ✅ Credenciales válidas (BCrypt verification)
- ✅ Código 2FA válido si está habilitado
- ✅ Cuenta no bloqueada por intentos fallidos

**Funcionalidades:**
- Generación de JWT con claims personalizados
- Creación de RefreshToken hasheado
- Registro de sesión con device tracking
- Reset de contador de intentos fallidos

---

#### 5. Refresh Token

**POST** `/api/auth/refresh`

**Request:**
```json
{
  "refreshToken": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

**Response:** `200 OK`
```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "new-token-guid-here",
  "expiresIn": 300
}
```

**Funcionalidades:**
- ✅ **Token Rotation** - Nuevo refresh token en cada llamada
- ✅ Invalidación automática del token anterior
- ✅ Actualización de última actividad de sesión
- ✅ Validación de expiración (7 días por defecto)

---

#### 6. Logout

**POST** `/api/auth/logout`

**Request:**
```json
{
  "refreshToken": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

**Response:** `204 No Content`

**Funcionalidades:**
- Revocación inmediata del refresh token
- Limpieza de sesión activa
- Invalidación del token en base de datos

---

### Recuperación de Contraseña

#### 7. Solicitar Reset de Password

**POST** `/api/auth/forgot-password`

**Request:**
```json
{
  "email": "john@example.com"
}
```

**Response:** `204 No Content` (siempre, incluso si el email no existe)

**Protecciones:**
- ⚠️ **User Enumeration Prevention** - Respuesta idéntica
- Email enviado solo si el usuario existe
- Token válido por 10 minutos

---

#### 8. Resetear Password

**POST** `/api/auth/reset-password`

**Request:**
```json
{
  "email": "john@example.com",
  "token": "reset-token-here",
  "newPassword": "NewSecurePass123!"
}
```

**Response:** `204 No Content`

**Validaciones:**
- Token válido y no expirado
- Nueva contraseña cumple requisitos de complejidad
- Token de un solo uso (se invalida tras el uso)

---

### Two-Factor Authentication (2FA)

#### 9. Setup 2FA - Generar QR Code

**POST** `/api/auth/2fa/setup` 🔒 **Requiere autenticación**

**Response:** `200 OK`
```json
{
  "qrCodeUri": "otpauth://totp/Psikora:john@example.com?secret=JBSWY3DPEHPK3PXP&issuer=Psikora",
  "manualEntryKey": "JBSWY3DPEHPK3PXP"
}
```

**Funcionalidades:**
- Generación de secreto TOTP (OTP.NET)
- URI para QR Code compatible con Google Authenticator, Authy, etc.
- Clave manual para entrada en apps de autenticación
- **No habilita 2FA** hasta validar el código

---

#### 10. Habilitar 2FA

**POST** `/api/auth/manage/2fa/enable` 🔒 **Requiere autenticación**

**Request:**
```json
{
  "code": "123456"
}
```

**Response:** `204 No Content`

**Funcionalidades:**
- Validación del código TOTP antes de habilitar
- Generación automática de 10 recovery codes únicos
- Almacenamiento seguro del secreto TOTP

**Eventos Disparados:**
- `UserTwoFactorEnabledDomainEvent` → Envía email de notificación de seguridad

**Recovery Codes generados:**
```
ABCD-1234-EFGH-5678
IJKL-9012-MNOP-3456
QRST-7890-UVWX-1234
YZAB-5678-CDEF-9012
... (10 códigos totales)
```

---

#### 11. Deshabilitar 2FA

**POST** `/api/auth/manage/2fa/disable` 🔒 **Requiere autenticación**

**Request:**
```json
{
  "password": "CurrentPassword123!"
}
```

**Response:** `204 No Content`

**Validaciones:**
- Contraseña actual correcta (verificación adicional de seguridad)
- Usuario tiene 2FA habilitado

**Funcionalidades:**
- Eliminación del secreto TOTP
- Eliminación de todos los recovery codes
- Limpieza completa de configuración 2FA

---

#### 12. Obtener Recovery Codes

**GET** `/api/auth/manage/2fa/recovery-codes` 🔒 **Requiere autenticación**

**Response:** `200 OK`
```json
{
  "value": [
    "ABCD-1234-EFGH-5678",
    "IJKL-9012-MNOP-3456",
    "QRST-7890-UVWX-1234"
  ]
}
```

**Funcionalidades:**
- Solo muestra códigos no utilizados
- Protección con autenticación JWT

---

#### 13. Regenerar Recovery Codes

**POST** `/api/auth/manage/2fa/recovery-codes` 🔒 **Requiere autenticación**

**Response:** `200 OK`
```json
{
  "value": [
    "NEW1-ABCD-NEW2-EFGH",
    "NEW3-IJKL-NEW4-MNOP",
    "NEW5-QRST-NEW6-UVWX",
    "NEW7-YZAB-NEW8-CDEF",
    "NEW9-GHIJ-N10A-KLMN",
    "N11B-OPQR-N12C-STUV",
    "N13D-WXYZ-N14E-ABCD",
    "N15F-EFGH-N16G-IJKL",
    "N17H-MNOP-N18I-QRST",
    "N19J-UVWX-N20K-YZAB"
  ]
}
```

**Funcionalidades:**
- Invalidación de códigos antiguos
- Generación de 10 nuevos códigos únicos
- Retorno inmediato para que el usuario los guarde

---

### Configuración JWT

**Estructura del Token:**

```json
{
  "sub": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "email": "john@example.com",
  "username": "johndoe",
  "jti": "token-unique-id",
  "iat": 1234567890,
  "exp": 1234568190,
  "nbf": 1234567890,
  "iss": "psikora_api",
  "aud": "psikora_api_users"
}
```

**Tiempos de Expiración:**

| Token Type | Duración | Configurable |
|-----------|----------|--------------|
| Access Token | 5 minutos | ✅ `AccessTokenExpirationMinutes` |
| Refresh Token | 7 días | ✅ `RefreshTokenExpirationDays` |
| Email Confirmation | 15 minutos | ✅ `ConfirmEmailTokenExpirationMinutes` |
| Password Reset | 10 minutos | ✅ `ResetPasswordTokenExpirationMinutes` |

**Algoritmo de Firma:** HMAC-SHA256

---

## 👥 Roles y Permisos (RBAC)

Sistema completo de **Role-Based Access Control** con tracking de auditoría.

### Value Objects del Sistema RBAC

#### Role

```csharp
public sealed class Role : ValueObject
{
    public string Name { get; }              // "Admin", "Manager", "User"
    public string Description { get; }        // Descripción del rol
    public bool IsSystemRole { get; }         // Roles protegidos
    
    // Validaciones:
    // - Name: 2-50 caracteres, alfanumérico, guiones
    // - Description: máx 200 caracteres
    // - Regex: ^[a-zA-Z0-9_-]+$
}
```

#### Permission

```csharp
public sealed class Permission : ValueObject
{
    public string Name { get; }              // "create_user", "delete_post"
    public string Category { get; }          // "Users", "Posts", "Settings"
    public string Description { get; }        // Descripción del permiso
    
    // Funcionalidades:
    // - GetFullName() → "Users.create_user"
    // - BelongsToCategory(category)
    // - IsChildOf(parentPermission)
    
    // Validaciones:
    // - Name: 3-100 caracteres
    // - Category: máx 50 caracteres
    // - Description: máx 300 caracteres
    // - Regex: ^[a-zA-Z0-9_.-]+$
}
```

### Entidades de Asignación

#### UserRole

```csharp
public sealed class UserRole : Entity
{
    public Guid UserId { get; }
    public Role Role { get; }
    public Guid AssignedBy { get; }
    public DateTime AssignedAt { get; }
    public DateTime? RevokedAt { get; }
    public Guid? RevokedBy { get; }
    public bool IsActive { get; }
    
    // Métodos de negocio:
    // - Assign(userId, role, assignedBy)
    // - Revoke(revokedBy)
    // - IsValid()
    // - IsValidAt(dateTime)
    // - CanBeRevoked()
}
```

#### UserPermission

```csharp
public sealed class UserPermission : Entity
{
    public Guid UserId { get; }
    public Permission Permission { get; }
    public Guid GrantedBy { get; }
    public DateTime GrantedAt { get; }
    public DateTime? RevokedAt { get; }
    public Guid? RevokedBy { get; }
    public bool IsActive { get; }
    
    // Métodos de negocio:
    // - Grant(userId, permission, grantedBy)
    // - Revoke(revokedBy)
    // - IsValid()
    // - BelongsToCategory(categoryName)
}
```

### Comandos de Roles

#### Asignar Rol

**POST** `/api/users/{userId}/roles/assign` 🔒 **Requiere permiso**

**Request:**
```json
{
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "roleName": "Manager"
}
```

**Response:** `204 No Content`

**Validaciones:**
- Usuario existe
- Rol existe
- Usuario no tiene ya ese rol activo
- Usuario autenticado tiene permiso para asignar roles

**Eventos Disparados:**
- `UserRoleAssignedDomainEvent`

---

#### Revocar Rol

**POST** `/api/users/{userId}/roles/revoke` 🔒 **Requiere permiso**

**Request:**
```json
{
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "roleName": "Manager"
}
```

**Response:** `204 No Content`

**Validaciones:**
- Usuario tiene el rol activo
- El rol no es un rol de sistema (protegido)
- Usuario autenticado tiene permiso para revocar roles

**Eventos Disparados:**
- `UserRoleRevokedDomainEvent`

---

### Comandos de Permisos

#### Otorgar Permiso

**POST** `/api/users/{userId}/permissions/grant` 🔒 **Requiere permiso**

**Request:**
```json
{
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "permissionName": "create_user",
  "category": "Users"
}
```

**Response:** `204 No Content`

**Eventos Disparados:**
- `UserPermissionGrantedDomainEvent`

---

#### Revocar Permiso

**POST** `/api/users/{userId}/permissions/revoke` 🔒 **Requiere permiso**

**Request:**
```json
{
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "permissionName": "create_user",
  "category": "Users"
}
```

**Response:** `204 No Content`

---

### Queries de Roles y Permisos

#### Obtener Roles del Usuario

**GET** `/api/users/{userId}/roles` 🔒 **Requiere autenticación**

**Response:** `200 OK`
```json
{
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "roles": [
    {
      "name": "Admin",
      "description": "Administrator with full access",
      "isSystemRole": true,
      "assignedAt": "2024-01-15T10:30:00Z",
      "assignedBy": "system-admin-id"
    },
    {
      "name": "Manager",
      "description": "Department manager",
      "isSystemRole": false,
      "assignedAt": "2024-02-01T14:20:00Z",
      "assignedBy": "hr-manager-id"
    }
  ]
}
```

---

#### Obtener Permisos de un Rol

**GET** `/api/roles/{roleName}/permissions` 🔒 **Requiere autenticación**

**Response:** `200 OK`
```json
{
  "roleName": "Manager",
  "permissions": [
    {
      "name": "view_users",
      "category": "Users",
      "fullName": "Users.view_users",
      "description": "View user list"
    },
    {
      "name": "create_report",
      "category": "Reports",
      "fullName": "Reports.create_report",
      "description": "Create new reports"
    }
  ]
}
```

---

### Métodos de Dominio para RBAC

**En la entidad User:**

```csharp
// Asignación de roles
public Result AssignRole(Role role, Guid assignedBy)

// Revocación de roles
public Result RevokeRole(string roleName, Guid revokedBy)

// Verificación de roles
public bool HasRole(string roleName)

// Obtener roles activos
public IReadOnlyCollection<UserRole> GetActiveRoles()

// Otorgamiento de permisos
public Result GrantPermission(Permission permission, Guid grantedBy)

// Revocación de permisos
public Result RevokePermission(string permissionName, string category, Guid revokedBy)

// Verificación de permisos
public bool HasPermission(string permissionName)

// Obtener permisos efectivos (directos + de roles)
public IReadOnlyCollection<Permission> GetEffectivePermissions()
```

---

## 🌐 Autenticación Social (OAuth)

Sistema completo de autenticación con proveedores externos.

### Value Object: ExternalProvider

```csharp
public sealed class ExternalProvider : ValueObject
{
    public string ProviderName { get; }      // "Google", "Facebook", "Microsoft"
    public string ProviderId { get; }        // ID único del usuario en el proveedor
    public string DisplayName { get; }       // Nombre amigable para UI
    
    // Métodos helper:
    // - IsGoogle()
    // - IsFacebook()
    // - IsMicrosoft()
}
```

### Entidad: ExternalIdentity

```csharp
public sealed class ExternalIdentity : Entity
{
    public Guid UserId { get; }
    public ExternalProvider Provider { get; }
    public string ExternalEmail { get; }
    public string? ExternalName { get; }
    public DateTime LinkedAt { get; }
    public DateTime LastUsedAt { get; }
    public DateTime? UnlinkedAt { get; }
    public bool IsActive { get; }
    
    // Métodos de negocio:
    // - Link(userId, provider, externalEmail, externalName)
    // - Unlink()
    // - RecordUsage()
    // - UpdateExternalInfo(newEmail, newName)
    // - IsValid()
}
```

### Comandos de Autenticación Social

#### Login con Google

**POST** `/api/auth/social/google/login`

**Request:**
```json
{
  "idToken": "eyJhbGciOiJSUzI1NiIsImtpZCI6IjFl...",
  "deviceInfo": {
    "deviceType": "Mobile",
    "os": "Android 13",
    "browser": "Chrome Mobile 120",
    "userAgent": "Mozilla/5.0..."
  },
  "sessionMetadata": {
    "ipAddress": "192.168.1.1",
    "location": "Madrid, Spain"
  }
}
```

**Response:** `200 OK`
```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "expiresIn": 300,
  "isNewUser": false,
  "provider": "Google"
}
```

**Flujo:**
1. Validar el ID Token con Google API
2. Extraer email y nombre del usuario
3. **Si el usuario NO existe:**
   - Crear nuevo usuario automáticamente
   - Email confirmado por defecto (validado por Google)
   - Username generado automáticamente
   - Sin contraseña (solo OAuth)
   - Vincular proveedor Google
4. **Si el usuario existe:**
   - Buscar por email
   - Si no tiene Google vinculado, vincularlo
   - Si ya lo tiene, actualizar `LastUsedAt`
5. Generar tokens JWT y refresh token
6. Crear sesión con device tracking

**Eventos Disparados:**
- `SocialLoginSuccessfulDomainEvent`
- `ExternalProviderLinkedDomainEvent` (si es nuevo vínculo)

---

#### Vincular Proveedor Externo

**POST** `/api/auth/social/link` 🔒 **Requiere autenticación**

**Request:**
```json
{
  "providerName": "Google",
  "idToken": "eyJhbGciOiJSUzI1NiIsImtpZCI6IjFl..."
}
```

**Response:** `204 No Content`

**Validaciones:**
- Usuario autenticado
- Token válido del proveedor
- Proveedor no está ya vinculado a esta cuenta
- Email del proveedor no está vinculado a otra cuenta

**Eventos Disparados:**
- `ExternalProviderLinkedDomainEvent`

---

#### Desvincular Proveedor Externo

**POST** `/api/auth/social/unlink` 🔒 **Requiere autenticación**

**Request:**
```json
{
  "providerName": "Google"
}
```

**Response:** `204 No Content`

**Validaciones Críticas:**
- ⚠️ **Protección contra Orphan Accounts:**
  - Si el usuario NO tiene contraseña, debe tener al menos 1 proveedor vinculado
  - No se permite desvincular el último proveedor si no hay contraseña
  - Error: "Cannot unlink last provider without a password"

**Eventos Disparados:**
- `ExternalProviderUnlinkedDomainEvent`

---

#### Obtener Proveedores Vinculados

**GET** `/api/auth/social/linked-providers` 🔒 **Requiere autenticación**

**Response:** `200 OK`
```json
{
  "providers": [
    {
      "providerName": "Google",
      "externalEmail": "john@gmail.com",
      "externalName": "John Doe",
      "linkedAt": "2024-01-15T10:30:00Z",
      "lastUsedAt": "2024-03-20T14:25:00Z",
      "isActive": true
    },
    {
      "providerName": "Facebook",
      "externalEmail": "john@facebook.com",
      "externalName": "John D.",
      "linkedAt": "2024-02-01T09:15:00Z",
      "lastUsedAt": "2024-02-01T09:15:00Z",
      "isActive": true
    }
  ],
  "hasPassword": true,
  "canUnlinkProviders": true
}
```

---

### Métodos de Dominio para OAuth

**En la entidad User:**

```csharp
// Vincular proveedor externo
public Result LinkExternalProvider(
    ExternalProvider provider, 
    string externalEmail, 
    string? externalName)

// Desvincular proveedor externo
public Result UnlinkExternalProvider(string providerName)

// Verificar si tiene proveedor
public bool HasExternalProvider(string providerName)

// Obtener proveedor específico
public ExternalIdentity? GetExternalProvider(string providerName)

// Obtener proveedores activos
public IReadOnlyCollection<ExternalIdentity> GetActiveExternalProviders()

// Contar proveedores vinculados
public int GetExternalProvidersCount()

// Verificar si puede desvincular
public bool CanUnlinkExternalProvider()

// Verificar si tiene contraseña
public bool HasPassword()
```

---

## 📱 Gestión de Sesiones

Sistema avanzado de gestión de sesiones multi-dispositivo.

### Value Objects de Sesión

#### DeviceInfo

```csharp
public sealed class DeviceInfo : ValueObject
{
    public string DeviceType { get; }        // "Desktop", "Mobile", "Tablet"
    public string OS { get; }                // "Windows 11", "Android 13"
    public string Browser { get; }           // "Chrome 120", "Safari 17"
    public string UserAgent { get; }         // User agent completo
    
    // Métodos:
    // - Create(deviceType, os, browser, userAgent)
    // - CreateUnknown()
    // - IsKnownDevice()
    // - GetDisplayName() → "Desktop - Windows 11 (Chrome 120)"
    
    // Validaciones:
    // - DeviceType: máx 50 caracteres
    // - OS: máx 100 caracteres
    // - Browser: máx 100 caracteres
    // - UserAgent: máx 500 caracteres
}
```

#### SessionMetadata

```csharp
public sealed class SessionMetadata : ValueObject
{
    public string IPAddress { get; }         // IPv4 o IPv6
    public string? Location { get; }         // "Madrid, Spain"
    public DateTime LastActivity { get; }
    public DateTime CreatedAt { get; }
    
    // Métodos:
    // - Create(ipAddress, location, lastActivity, createdAt)
    // - CreateNew(ipAddress, location)
    // - UpdateLastActivity(lastActivity)
    // - IsStale(maxInactivity)
    // - GetSessionDuration()
    // - GetInactivityDuration()
    
    // Validaciones:
    // - IPAddress: formato válido (System.Net.IPAddress)
    // - Location: máx 200 caracteres
    // - Validación temporal (no en el futuro)
}
```

### Entidad RefreshToken Extendida

```csharp
public sealed class RefreshToken : Entity
{
    public string TokenHash { get; }
    public DateTime ExpiresAt { get; }
    public bool Revoked { get; }
    public Guid UserId { get; }
    
    // Session Management
    public DeviceInfo DeviceInfo { get; }
    public SessionMetadata SessionMetadata { get; }
    
    // Métodos de negocio:
    // - Create(tokenHash, expiresAt, userId, deviceInfo, sessionMetadata)
    // - Revoke(reason)
    // - UpdateLastActivity()
    // - IsSessionStale(maxInactivity)
    // - IsSameDevice(otherDevice)
    // - IsSameSession(ipAddress)
    // - GetSessionDisplayName()
}
```

### Comandos de Gestión de Sesiones

#### Obtener Sesiones Activas

**GET** `/api/users/sessions/active` 🔒 **Requiere autenticación**

**Response:** `200 OK`
```json
{
  "sessions": [
    {
      "sessionId": "token-guid-1",
      "deviceInfo": {
        "deviceType": "Desktop",
        "os": "Windows 11",
        "browser": "Chrome 120",
        "displayName": "Desktop - Windows 11 (Chrome 120)"
      },
      "sessionMetadata": {
        "ipAddress": "192.168.1.100",
        "location": "Madrid, Spain",
        "lastActivity": "2024-03-20T15:30:00Z",
        "createdAt": "2024-03-20T10:00:00Z"
      },
      "isCurrent": true,
      "sessionDuration": "05:30:00",
      "inactivityDuration": "00:05:00"
    },
    {
      "sessionId": "token-guid-2",
      "deviceInfo": {
        "deviceType": "Mobile",
        "os": "iOS 17",
        "browser": "Safari 17",
        "displayName": "Mobile - iOS 17 (Safari 17)"
      },
      "sessionMetadata": {
        "ipAddress": "10.0.0.50",
        "location": "Barcelona, Spain",
        "lastActivity": "2024-03-20T12:00:00Z",
        "createdAt": "2024-03-15T08:00:00Z"
      },
      "isCurrent": false,
      "sessionDuration": "5.07:30:00",
      "inactivityDuration": "03:30:00"
    }
  ],
  "totalSessions": 2,
  "activeSessions": 2
}
```

---

#### Obtener Historial de Sesiones

**GET** `/api/users/sessions/history` 🔒 **Requiere autenticación**

**Query Parameters:**
- `pageSize`: número de resultados por página (default: 20)
- `pageNumber`: número de página (default: 1)
- `includeActive`: incluir sesiones activas (default: true)

**Response:** `200 OK`
```json
{
  "sessions": [
    {
      "sessionId": "token-guid-1",
      "deviceInfo": { "..." },
      "sessionMetadata": { "..." },
      "createdAt": "2024-03-20T10:00:00Z",
      "revokedAt": null,
      "revokedReason": null,
      "isActive": true
    },
    {
      "sessionId": "token-guid-old",
      "deviceInfo": { "..." },
      "sessionMetadata": { "..." },
      "createdAt": "2024-03-10T14:00:00Z",
      "revokedAt": "2024-03-15T16:30:00Z",
      "revokedReason": "Manual revocation",
      "isActive": false
    }
  ],
  "pageNumber": 1,
  "pageSize": 20,
  "totalCount": 15,
  "totalPages": 1
}
```

---

#### Revocar Sesión Específica

**POST** `/api/users/sessions/revoke` 🔒 **Requiere autenticación**

**Request:**
```json
{
  "sessionId": "token-guid-to-revoke"
}
```

**Response:** `204 No Content`

**Validaciones:**
- Sesión existe y pertenece al usuario autenticado
- Sesión está activa (no revocada previamente)

**Eventos Disparados:**
- `UserSessionRevokedDomainEvent`

---

#### Revocar Todas las Sesiones

**POST** `/api/users/sessions/revoke-all` 🔒 **Requiere autenticación**

**Request:**
```json
{
  "exceptCurrentSession": true
}
```

**Response:** `200 OK`
```json
{
  "revokedCount": 5,
  "message": "All sessions except current have been revoked"
}
```

**Funcionalidades:**
- `exceptCurrentSession: true` - Mantiene la sesión actual activa
- `exceptCurrentSession: false` - Revoca TODAS las sesiones (incluyendo la actual)

**Uso común:**
- Cambio de contraseña
- Sospecha de compromiso de cuenta
- "Cerrar sesión en todos los dispositivos"

---

### Métodos de Dominio para Sesiones

**En la entidad User:**

```csharp
// Obtener sesiones activas
public IReadOnlyCollection<RefreshToken> GetActiveSessions()

// Verificar si tiene sesiones activas
public bool HasActiveSession()

// Revocar todas las sesiones
public Result RevokeAllSessions(string reason)

// Revocar sesiones excepto una
public Result RevokeSessionsExcept(Guid keepTokenId, string reason)
```

---

## 🛡️ Rate Limiting y Seguridad

Sistema multinivel de protección contra ataques.

### Algoritmos de Rate Limiting

#### 1. Fixed Window

Ventana temporal fija con contador de requests.

```
Ventana de 1 hora:
[12:00 - 13:00] → 100 requests permitidos
[13:00 - 14:00] → Reset, nuevamente 100 requests

Ventaja: Simple y eficiente
Desventaja: "Burst" al inicio de ventana
```

#### 2. Sliding Window

Ventana temporal que se desliza con cada request.

```
Window de 1 hora deslizante:
Request en 12:30 → Cuenta requests desde 11:30
Request en 12:45 → Cuenta requests desde 11:45

Ventaja: Más preciso, previene bursts
Desventaja: Más memoria (lista de timestamps)
```

#### 3. Token Bucket

Cubeta de tokens que se recarga gradualmente.

```
Capacidad: 100 tokens
Recarga: 10 tokens/minuto

Cada request consume 1 token
Si tokens = 0 → Bloqueado hasta recarga

Ventaja: Permite ráfagas controladas
Desventaja: Más complejo de implementar
```

### Configuración de Rate Limiting

**En `appsettings.json`:**

```json
{
  "RateLimiting": {
    "Enabled": true,
    "Policies": {
      "auth:login": {
        "Algorithm": "SlidingWindow",
        "PermitLimit": 5,
        "WindowSeconds": 300,
        "Description": "5 login attempts per 5 minutes"
      },
      "auth:register": {
        "Algorithm": "FixedWindow",
        "PermitLimit": 3,
        "WindowSeconds": 3600,
        "Description": "3 registrations per hour"
      },
      "auth:refresh": {
        "Algorithm": "TokenBucket",
        "PermitLimit": 10,
        "WindowSeconds": 60,
        "Description": "10 token refreshes per minute"
      },
      "auth:general": {
        "Algorithm": "SlidingWindow",
        "PermitLimit": 20,
        "WindowSeconds": 60,
        "Description": "20 auth requests per minute"
      },
      "api:general": {
        "Algorithm": "TokenBucket",
        "PermitLimit": 100,
        "WindowSeconds": 60,
        "Description": "100 API requests per minute"
      }
    },
    "FailedAttempts": {
      "ThresholdForLockout": 3,
      "LockoutDurationMinutes": 5,
      "TrackingWindowMinutes": 60
    }
  }
}
```

### Tabla de Límites por Endpoint

| Endpoint | Límite | Ventana | Algoritmo | Propósito |
|----------|--------|---------|-----------|-----------|
| `/api/auth/login` | 5 | 5 min | Sliding Window | Anti brute-force |
| `/api/auth/register` | 3 | 1 hora | Fixed Window | Anti spam |
| `/api/auth/refresh` | 10 | 1 min | Token Bucket | Anti abuse |
| `/api/auth/forgot-password` | 3 | 1 hora | Fixed Window | Anti enumeration |
| `/api/auth/confirm-email` | 5 | 1 hora | Fixed Window | Anti abuse |
| `/api/auth/*` (general) | 20 | 1 min | Sliding Window | Protección general |
| `/api/*` (general) | 100 | 1 min | Token Bucket | Rate limit global |

### Account Lockout Progresivo

Sistema de bloqueo escalonado basado en intentos fallidos:

| Intentos Fallidos | Duración de Bloqueo | Acción |
|-------------------|---------------------|--------|
| 3 intentos | 5 minutos | Primer bloqueo temporal |
| 5 intentos | 15 minutos | Bloqueo moderado |
| 7 intentos | 1 hora | Bloqueo severo |
| 10+ intentos | 24 horas | Bloqueo máximo |

**Características:**
- ✅ Ventana de tracking: 60 minutos
- ✅ Reset automático tras login exitoso
- ✅ Contador persistente en cache
- ✅ Notificación al usuario del tiempo de espera

**Eventos Disparados:**
- `UserAccountLockedDomainEvent`
- `SuspiciousLoginDetectedDomainEvent`

### Interfaz IRateLimitingService

```csharp
public interface IRateLimitingService
{
    // Verificar límite de rate
    Task<Result<RateLimitResult>> CheckRateLimitAsync(
        string key, 
        RateLimitPolicy policy, 
        CancellationToken cancellationToken);
    
    // Registrar intento fallido
    Task<int> RecordFailedAttemptAsync(
        string identifier, 
        CancellationToken cancellationToken);
    
    // Resetear contador de intentos
    Task ResetFailedAttemptsAsync(
        string identifier, 
        CancellationToken cancellationToken);
    
    // Obtener intentos fallidos actuales
    Task<int> GetFailedAttemptsAsync(
        string identifier, 
        CancellationToken cancellationToken);
    
    // Verificar si está bloqueado
    Task<bool> IsLockedOutAsync(
        string identifier, 
        CancellationToken cancellationToken);
    
    // Obtener fecha de desbloqueo
    Task<DateTime?> GetLockoutExpirationAsync(
        string identifier, 
        CancellationToken cancellationToken);
}
```

### Respuestas de Rate Limiting

**429 Too Many Requests:**

```json
{
  "type": "https://tools.ietf.org/html/rfc6585#section-4",
  "title": "Too Many Requests",
  "status": 429,
  "detail": "Rate limit exceeded. Retry after 2024-03-20T15:45:00Z UTC",
  "retryAfter": "2024-03-20T15:45:00Z",
  "limit": 5,
  "remaining": 0,
  "windowSeconds": 300
}
```

**Account Locked:**

```json
{
  "type": "https://tools.ietf.org/html/rfc6585#section-4",
  "title": "Account Locked",
  "status": 423,
  "detail": "Account locked due to multiple failed attempts. Try again after 2024-03-20T16:00:00Z UTC",
  "lockoutExpiration": "2024-03-20T16:00:00Z",
  "failedAttempts": 5,
  "lockoutDuration": "00:15:00"
}
```

---

## 🔔 Eventos de Dominio

Sistema completo de eventos para side effects y auditoría.

### Eventos Implementados

#### Autenticación (3 eventos)

```csharp
// Usuario registrado
public record UserRegisteredDomainEvent(Guid UserId) : IDomainEvent;
// Handler: Envía email de confirmación automáticamente

// Email confirmado
public record UserEmailConfirmedDomainEvent(Guid UserId) : IDomainEvent;
// Handler: Logging para analytics

// 2FA habilitado
public record UserTwoFactorEnabledDomainEvent(Guid UserId) : IDomainEvent;
// Handler: Envía email de notificación de seguridad
```

#### Roles y Permisos (3 eventos)

```csharp
// Rol asignado
public record UserRoleAssignedDomainEvent(
    Guid UserRoleId,
    Guid UserId,
    string RoleName,
    Guid AssignedBy) : IDomainEvent;

// Rol revocado
public record UserRoleRevokedDomainEvent(
    Guid UserRoleId,
    Guid UserId,
    string RoleName,
    Guid RevokedBy) : IDomainEvent;

// Permiso otorgado
public record UserPermissionGrantedDomainEvent(
    Guid UserId,
    string PermissionName,
    string Category,
    Guid GrantedBy) : IDomainEvent;
```

#### Autenticación Social (3 eventos)

```csharp
// Proveedor vinculado
public record ExternalProviderLinkedDomainEvent(
    Guid ExternalIdentityId,
    Guid UserId,
    string ProviderName,
    string ProviderId,
    string ExternalEmail) : IDomainEvent;

// Proveedor desvinculado
public record ExternalProviderUnlinkedDomainEvent(
    Guid ExternalIdentityId,
    Guid UserId,
    string ProviderName,
    string ProviderId) : IDomainEvent;

// Login social exitoso
public record SocialLoginSuccessfulDomainEvent(
    Guid UserId,
    string ProviderName,
    string ExternalEmail) : IDomainEvent;
```

#### Seguridad (4 eventos)

```csharp
// Cuenta bloqueada
public record UserAccountLockedDomainEvent(
    Guid UserId,
    int FailedAttempts,
    DateTime LockoutExpiration) : IDomainEvent;

// Login sospechoso detectado
public record SuspiciousLoginDetectedDomainEvent(
    Guid UserId,
    string IPAddress,
    string Location,
    string Reason) : IDomainEvent;

// Actividad sospechosa genérica
public record SuspiciousActivityDomainEvent(
    Guid UserId,
    string ActivityType,
    string Description) : IDomainEvent;

// Sesión revocada
public record UserSessionRevokedDomainEvent(
    Guid SessionId,
    Guid UserId,
    string Reason) : IDomainEvent;
```

### Infraestructura de Eventos

#### Dispatching Automático

```csharp
// En ApplicationDbContext.SaveChangesAsync()
public override async Task<int> SaveChangesAsync(
    CancellationToken cancellationToken = default)
{
    // 1. Guardar cambios en la base de datos
    var result = await base.SaveChangesAsync(cancellationToken);
    
    // 2. Obtener eventos de las entidades
    var domainEvents = ChangeTracker
        .Entries<Entity>()
        .SelectMany(e => e.Entity.GetDomainEvents())
        .ToList();
    
    // 3. Limpiar eventos de las entidades
    foreach (var entry in ChangeTracker.Entries<Entity>())
    {
        entry.Entity.ClearDomainEvents();
    }
    
    // 4. Despachar eventos
    foreach (var domainEvent in domainEvents)
    {
        await _domainEventDispatcher.DispatchAsync(
            domainEvent, cancellationToken);
    }
    
    return result;
}
```

#### Event Handlers

```csharp
// Interfaz genérica
public interface IDomainEventHandler<in TDomainEvent> 
    where TDomainEvent : IDomainEvent
{
    Task Handle(
        TDomainEvent domainEvent, 
        CancellationToken cancellationToken);
}

// Ejemplo: Handler de registro
public class UserRegisteredDomainEventHandler 
    : IDomainEventHandler<UserRegisteredDomainEvent>
{
    private readonly IAuthEmailSender _emailSender;
    private readonly ILogger<UserRegisteredDomainEventHandler> _logger;
    
    public async Task Handle(
        UserRegisteredDomainEvent domainEvent, 
        CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Sending confirmation email to user {UserId}", 
            domainEvent.UserId);
        
        await _emailSender.SendConfirmationEmailAsync(
            domainEvent.UserId, 
            cancellationToken);
    }
}
```

### Registro Automático de Handlers

Con **Scrutor**:

```csharp
services.Scan(scan => scan
    .FromAssemblies(typeof(IDomainEventHandler<>).Assembly)
    .AddClasses(classes => classes
        .AssignableTo(typeof(IDomainEventHandler<>)))
    .AsImplementedInterfaces()
    .WithScopedLifetime());
```

---

## 🔗 API Endpoints

### Resumen de Endpoints

**Total de Endpoints: 25+**

| Categoría | Endpoints | Autenticación Requerida |
|-----------|-----------|------------------------|
| **Autenticación Básica** | 8 | Parcial |
| **Two-Factor Authentication** | 5 | Sí |
| **Roles** | 4 | Sí |
| **Permisos** | 2 | Sí |
| **Autenticación Social** | 4 | Parcial |
| **Gestión de Sesiones** | 4 | Sí |
| **Usuario** | 1 | Sí |

### Swagger Documentation

**URL:** http://localhost:8000/swagger

**Características:**
- 📚 Documentación interactiva completa
- 🔒 Soporte para autenticación JWT
- 🧪 Prueba de endpoints directamente
- 📝 Ejemplos de request/response
- 🏷️ Agrupación por tags (Auth, Users, Roles, Sessions)

**Autenticación en Swagger:**

1. Hacer login: `POST /api/auth/login`
2. Copiar el `accessToken`
3. Click en "Authorize" 🔓
4. Ingresar: `Bearer {tu-token-aquí}`
5. Click "Authorize" ✅
6. Ahora puedes probar endpoints protegidos

---

## 🎯 Patrones y Prácticas

### Domain-Driven Design (DDD)

#### Agregados

**User (Aggregate Root):**
- Entidad raíz con invariantes protegidos
- Colecciones encapsuladas (RefreshTokens, Roles, Permissions, ExternalIdentities)
- Factory methods para creación válida
- Métodos de negocio con validación

**RefreshToken:**
- Agregado independiente con ciclo de vida propio
- Asociación con User mediante UserId
- Session tracking incorporado

#### Value Objects

```csharp
// Email - Validación y normalización
var emailResult = Email.Create("john@example.com");
if (emailResult.IsSuccess)
{
    var email = emailResult.Value;
    Console.WriteLine(email); // john@example.com (normalizado)
}

// UserName - Reglas de negocio
var usernameResult = UserName.Create("johndoe");

// PersonName - Composición
var personNameResult = PersonName.Create("John", "Doe");

// Role - RBAC
var roleResult = Role.Create("Manager", "Department manager");

// Permission - Granularidad
var permissionResult = Permission.Create(
    "create_user", "Users", "Create new users");

// DeviceInfo - Session tracking
var deviceResult = DeviceInfo.Create(
    "Desktop", "Windows 11", "Chrome 120", "Mozilla/5.0...");

// SessionMetadata - Auditoría
var sessionResult = SessionMetadata.Create(
    "192.168.1.1", "Madrid, Spain");
```

#### Domain Services

```csharp
// UserDomainService - Lógica compleja de creación
public class UserDomainService
{
    private readonly IUserUniquenessChecker _uniquenessChecker;
    private readonly ICryptographyService _cryptographyService;
    
    public async Task<Result<User>> CreateUserAsync(
        PersonName personName,
        UserName userName,
        Email email,
        string password)
    {
        // 1. Validar unicidad
        var isUnique = await _uniquenessChecker.IsUniqueAsync(
            email, userName);
        
        // 2. Hash password
        var passwordHash = _cryptographyService.HashPassword(password);
        
        // 3. Crear usuario
        return User.Create(personName, userName, email, passwordHash);
    }
}

// AuthenticationDomainService - Validación de credenciales
// RoleAssignmentDomainService - Asignación de roles
// SessionManagementDomainService - Gestión de sesiones
// SocialAuthenticationDomainService - OAuth integration
```

#### Specifications

```csharp
// Especificaciones individuales
var activeSpec = new ActiveUsersSpecification();
var confirmedSpec = new ConfirmedEmailUsersSpecification();
var twoFactorSpec = new TwoFactorEnabledUsersSpecification();

// Composición con operadores lógicos
var activeAndConfirmed = activeSpec.And(confirmedSpec);
var activeOrTwoFactor = activeSpec.Or(twoFactorSpec);
var notActive = activeSpec.Not();

// Uso con repositorio
var users = await _userRepository.FindAsync(activeAndConfirmed);

// Por rol
var managerSpec = new ByRoleSpecification("Manager");
var managers = await _userRepository.FindAsync(managerSpec);
```

### CQRS Pattern

#### Commands (Write Operations)

```csharp
// Command - Inmutable con record
public record RegisterUserCommand(
    string FirstName,
    string LastName,
    string UserName,
    string Email,
    string Password) : ICommand<Guid>;

// Command Handler - Lógica de negocio
public class RegisterUserCommandHandler 
    : ICommandHandler<RegisterUserCommand, Guid>
{
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly UserDomainService _userDomainService;
    
    public async Task<Result<Guid>> Handle(
        RegisterUserCommand command, 
        CancellationToken cancellationToken)
    {
        // 1. Crear value objects
        var personNameResult = PersonName.Create(
            command.FirstName, command.LastName);
        var userNameResult = UserName.Create(command.UserName);
        var emailResult = Email.Create(command.Email);
        
        // 2. Crear usuario vía domain service
        var userResult = await _userDomainService.CreateUserAsync(
            personNameResult.Value,
            userNameResult.Value,
            emailResult.Value,
            command.Password);
        
        // 3. Persistir
        _userRepository.Add(userResult.Value);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        
        // 4. Eventos dispatched automáticamente
        
        return Result.Success(userResult.Value.Id);
    }
}
```

#### Queries (Read Operations)

```csharp
// Query - Solo lectura
public record GetUserByIdQuery(Guid UserId) : IQuery<UserDto>;

// Query Handler - Sin side effects
public class GetUserByIdQueryHandler 
    : IQueryHandler<GetUserByIdQuery, UserDto>
{
    private readonly IUserRepository _userRepository;
    
    public async Task<Result<UserDto>> Handle(
        GetUserByIdQuery query, 
        CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(
            query.UserId, cancellationToken);
        
        if (user is null)
            return Result.Failure<UserDto>(UserErrors.NotFound);
        
        return Result.Success(new UserDto
        {
            Id = user.Id,
            FullName = user.GetFullName(),
            Email = user.Email,
            UserName = user.UserName,
            // ...
        });
    }
}
```

### Result Pattern

```csharp
// Success
public Result<User> CreateUser()
{
    var user = User.Create(...);
    return Result.Success(user);
}

// Failure con error tipado
public Result<User> CreateUser()
{
    if (emailExists)
        return Result.Failure<User>(UserErrors.EmailAlreadyExists);
}

// Combinación de Results
var emailResult = Email.Create(emailString);
var usernameResult = UserName.Create(usernameString);

if (emailResult.IsFailure)
    return Result.Failure<User>(emailResult.Error);

if (usernameResult.IsFailure)
    return Result.Failure<User>(usernameResult.Error);

// Pattern matching
var result = await _handler.Handle(command, ct);

return result.Match(
    onSuccess: value => Results.Ok(value),
    onFailure: error => Results.Problem(
        statusCode: 400,
        detail: error.Description)
);
```

### Decorator Pattern

#### Validation Decorator

```csharp
public class ValidationCommandHandlerDecorator<TCommand, TResponse> 
    : ICommandHandler<TCommand, TResponse>
    where TCommand : ICommand<TResponse>
{
    private readonly ICommandHandler<TCommand, TResponse> _handler;
    private readonly IValidator<TCommand> _validator;
    
    public async Task<Result<TResponse>> Handle(
        TCommand command, 
        CancellationToken cancellationToken)
    {
        // 1. Validar con FluentValidation
        var validationResult = await _validator.ValidateAsync(
            command, cancellationToken);
        
        if (!validationResult.IsValid)
        {
            var errors = validationResult.Errors
                .Select(e => e.ErrorMessage)
                .ToList();
            
            return Result.Failure<TResponse>(
                Error.Validation("Validation.Failed", 
                string.Join(", ", errors)));
        }
        
        // 2. Ejecutar handler decorado
        return await _handler.Handle(command, cancellationToken);
    }
}

// Registro con Scrutor
services.Decorate(typeof(ICommandHandler<,>), 
    typeof(ValidationCommandHandlerDecorator<,>));
```

#### Logging Decorator

```csharp
public class LoggingCommandHandlerDecorator<TCommand, TResponse> 
    : ICommandHandler<TCommand, TResponse>
    where TCommand : ICommand<TResponse>
{
    private readonly ICommandHandler<TCommand, TResponse> _handler;
    private readonly ILogger<LoggingCommandHandlerDecorator<TCommand, TResponse>> _logger;
    
    public async Task<Result<TResponse>> Handle(
        TCommand command, 
        CancellationToken cancellationToken)
    {
        var commandName = typeof(TCommand).Name;
        
        _logger.LogInformation(
            "Executing command {CommandName}", commandName);
        
        var stopwatch = Stopwatch.StartNew();
        
        try
        {
            var result = await _handler.Handle(command, cancellationToken);
            
            stopwatch.Stop();
            
            _logger.LogInformation(
                "Command {CommandName} executed in {ElapsedMs}ms. Success: {IsSuccess}",
                commandName, stopwatch.ElapsedMilliseconds, result.IsSuccess);
            
            return result;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            
            _logger.LogError(ex,
                "Command {CommandName} failed after {ElapsedMs}ms",
                commandName, stopwatch.ElapsedMilliseconds);
            
            throw;
        }
    }
}
```

---

## 🧪 Testing

### Cobertura de Tests

**Total: 668 tests pasando (100%)**

```
┌─────────────────────────────────────────────────────────┐
│                    Domain Layer: 603 tests               │
├─────────────────────────────────────────────────────────┤
│  Value Objects              │  217 tests  │  ✅ 100%    │
│  - Email                    │   75 tests  │             │
│  - UserName                 │   71 tests  │             │
│  - PersonName               │   71 tests  │             │
│                                                           │
│  Entities                   │  178 tests  │  ✅ 100%    │
│  - User                     │  178 tests  │             │
│                                                           │
│  Domain Services            │  104 tests  │  ✅ 100%    │
│  - UserDomainService        │  104 tests  │             │
│                                                           │
│  Specifications             │  104 tests  │  ✅ 100%    │
│  - UserSpecifications       │  104 tests  │             │
└─────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────┐
│                 Application Layer: 65 tests              │
├─────────────────────────────────────────────────────────┤
│  Command Handlers           │   65 tests  │  ✅ 100%    │
│  - RegisterUserCommand      │   15 tests  │             │
│  - LoginUserCommand         │   12 tests  │             │
│  - RefreshTokenCommand      │   15 tests  │             │
│  - LogoutCommand            │    8 tests  │             │
│  - ConfirmEmailCommand      │    8 tests  │             │
│  - ResendConfirmationEmail  │    7 tests  │             │
│  - ForgotPasswordCommand    │    7 tests  │             │
│  - ResetPasswordCommand     │    8 tests  │             │
└─────────────────────────────────────────────────────────┘
```

### Ejecutar Tests

```bash
# Todos los tests
dotnet test

# Con output detallado
dotnet test --verbosity normal

# Tests del dominio
dotnet test --filter "FullyQualifiedName~Psikora.Domain.UnitTests"

# Tests de aplicación
dotnet test --filter "FullyQualifiedName~Psikora.Application.UnitTests"

# Con cobertura de código
dotnet test --collect:"XPlat Code Coverage"

# Generar reporte HTML de cobertura
dotnet tool install -g dotnet-reportgenerator-globaltool
reportgenerator -reports:"**/coverage.cobertura.xml" -targetdir:"coveragereport" -reporttypes:Html
```

### Ejemplo de Test Unitario

```csharp
public class RegisterUserCommandHandlerTests
{
    [Fact]
    public async Task Handle_ValidCommand_ShouldRegisterUser()
    {
        // Arrange
        var command = new RegisterUserCommand(
            "John", 
            "Doe", 
            "johndoe", 
            "john@example.com", 
            "SecurePass123!");

        var mockRepository = new Mock<IUserRepository>();
        var mockUnitOfWork = new Mock<IUnitOfWork>();
        var mockDomainService = new Mock<UserDomainService>();
        
        mockDomainService
            .Setup(x => x.CreateUserAsync(
                It.IsAny<PersonName>(),
                It.IsAny<UserName>(),
                It.IsAny<Email>(),
                It.IsAny<string>()))
            .ReturnsAsync(Result.Success(User.Create(...)));
        
        var handler = new RegisterUserCommandHandler(
            mockRepository.Object,
            mockUnitOfWork.Object,
            mockDomainService.Object);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeEmpty();
        
        mockRepository.Verify(
            x => x.Add(It.IsAny<User>()), 
            Times.Once);
        
        mockUnitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), 
            Times.Once);
    }
    
    [Fact]
    public async Task Handle_DuplicateEmail_ShouldReturnFailure()
    {
        // Arrange
        var command = new RegisterUserCommand(
            "John", "Doe", "johndoe", 
            "existing@example.com", "SecurePass123!");

        var mockDomainService = new Mock<UserDomainService>();
        mockDomainService
            .Setup(x => x.CreateUserAsync(...))
            .ReturnsAsync(Result.Failure<User>(
                UserErrors.EmailAlreadyExists));

        var handler = new RegisterUserCommandHandler(...);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.EmailAlreadyExists);
    }
}
```

### Testing con FluentAssertions

```csharp
// Assertions más expresivas
result.IsSuccess.Should().BeTrue();
result.Value.Should().NotBeNull();
result.Value.Email.Should().Be("john@example.com");
result.Value.EmailConfirmed.Should().BeFalse();

// Colecciones
user.GetActiveRoles().Should().HaveCount(2);
user.GetActiveRoles().Should().Contain(r => r.Role.Name == "Admin");

// Excepciones
Action act = () => user.ConfirmEmail();
act.Should().NotThrow();

// Eventos de dominio
user.GetDomainEvents().Should().ContainSingle();
user.GetDomainEvents().Should().ContainItemsAssignableTo<UserRegisteredDomainEvent>();
```

---

## 💻 Desarrollo

### Comandos Útiles

#### Build

```bash
# Build completo
dotnet build Psikora.sln

# Build en release
dotnet build Psikora.sln -c Release

# Limpiar y rebuild
dotnet clean && dotnet build

# Restaurar paquetes NuGet
dotnet restore
```

#### Base de Datos

```bash
# Crear nueva migración
dotnet ef migrations add MigrationName \
  --project src/Infrastructure \
  --startup-project src/Presentation/PsikoraApi

# Aplicar migraciones
dotnet ef database update \
  --project src/Infrastructure \
  --startup-project src/Presentation/PsikoraApi

# Ver migraciones pendientes
dotnet ef migrations list \
  --project src/Infrastructure \
  --startup-project src/Presentation/PsikoraApi

# Generar script SQL
dotnet ef migrations script \
  --project src/Infrastructure \
  --startup-project src/Presentation/PsikoraApi \
  --output migrations.sql

# Revertir migración
dotnet ef database update PreviousMigrationName \
  --project src/Infrastructure \
  --startup-project src/Presentation/PsikoraApi

# Eliminar última migración
dotnet ef migrations remove \
  --project src/Infrastructure \
  --startup-project src/Presentation/PsikoraApi

# Ver SQL de migración
dotnet ef migrations script InitialMigration AddRoles \
  --project src/Infrastructure \
  --startup-project src/Presentation/PsikoraApi
```

**⚠️ IMPORTANTE:** Levanta Docker Compose antes de crear migraciones.

```bash
# Windows
migrate-dev.bat

# Linux/Mac
./migrate-dev.sh
```

#### Docker

```bash
# Levantar todos los servicios
docker compose up -d

# Levantar servicio específico
docker compose up -d psikora_api_db

# Ver logs en tiempo real
docker compose logs -f psikoraapi

# Ver logs de todos los servicios
docker compose logs -f

# Reconstruir imágenes
docker compose up -d --build

# Detener servicios
docker compose down

# Detener y eliminar volúmenes (⚠️ datos se pierden)
docker compose down -v

# Ver estado de servicios
docker compose ps

# Ejecutar comando en contenedor
docker compose exec psikoraapi bash

# Ver uso de recursos
docker stats
```

#### Desarrollo Local

```bash
# Ejecutar API en desarrollo
dotnet run --project src/Presentation/PsikoraApi

# Ejecutar con hot reload
dotnet watch --project src/Presentation/PsikoraApi

# Ejecutar tests con watch
dotnet watch test --project tests/Psikora.Domain.UnitTests

# Frontend Angular
cd src/Presentation/PsikoraWeb
npm install
npm start                    # Dev server en http://localhost:4200
npm run build                # Build para producción
npm run test                 # Ejecutar tests
```

### Convenciones de Código

#### Naming Conventions

```csharp
// Pascal Case - Clases, métodos públicos, propiedades
public class UserDomainService { }
public void CreateUser() { }
public string FullName { get; set; }

// Camel Case - Variables locales, parámetros
private string userName;
public void SetEmail(string emailAddress) { }

// Prefijo I - Interfaces
public interface IUserRepository { }

// Sufijos para CQRS
public record RegisterUserCommand(...) : ICommand<Guid>;
public record GetUserByIdQuery(...) : IQuery<UserDto>;
public class RegisterUserCommandHandler { }
public class GetUserByIdQueryHandler { }

// Sufijos para validación
public class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand> { }

// Sufijos para eventos
public record UserRegisteredDomainEvent(...) : IDomainEvent;
public class UserRegisteredDomainEventHandler { }
```

#### Organización de Archivos

```
Feature/
├── FeatureName.cs                    # Entidad/Agregado
├── FeatureNameCommand.cs             # Comando
├── FeatureNameCommandHandler.cs      # Handler del comando
├── FeatureNameCommandValidator.cs    # Validador
├── FeatureNameQuery.cs               # Query
├── FeatureNameQueryHandler.cs        # Handler del query
├── FeatureNameResponse.cs            # DTO de respuesta
├── IFeatureNameRepository.cs         # Repositorio
└── FeatureNameErrors.cs              # Errores de dominio
```

### Inyección de Dependencias

#### Registro por Capa

```csharp
// Program.cs
var builder = WebApplication.CreateBuilder(args);

// Application Layer
builder.Services.AddApplication();

// Infrastructure Layer
builder.Services.AddInfrastructure(builder.Configuration);

// Presentation Layer
builder.Services.AddControllers();
builder.Services.AddSwagger();

var app = builder.Build();
```

#### Registro Automático con Scrutor

```csharp
// Application/DependencyInjection.cs
public static IServiceCollection AddApplication(
    this IServiceCollection services)
{
    // Registro automático de Command Handlers
    services.Scan(scan => scan
        .FromAssemblies(typeof(ICommandHandler<,>).Assembly)
        .AddClasses(classes => classes
            .AssignableTo(typeof(ICommandHandler<,>)))
        .AsImplementedInterfaces()
        .WithScopedLifetime());
    
    // Registro automático de Query Handlers
    services.Scan(scan => scan
        .FromAssemblies(typeof(IQueryHandler<,>).Assembly)
        .AddClasses(classes => classes
            .AssignableTo(typeof(IQueryHandler<,>)))
        .AsImplementedInterfaces()
        .WithScopedLifetime());
    
    // Registro automático de Validators
    services.AddValidatorsFromAssembly(
        typeof(ICommand<>).Assembly);
    
    // Decorators (orden importante)
    services.Decorate(typeof(ICommandHandler<,>), 
        typeof(ValidationCommandHandlerDecorator<,>));
    services.Decorate(typeof(ICommandHandler<,>), 
        typeof(LoggingCommandHandlerDecorator<,>));
    
    return services;
}
```

### Manejo de Errores

#### Domain Errors

```csharp
public static class UserErrors
{
    public static Error NotFound = new(
        "User.NotFound",
        "User not found");
    
    public static Error EmailAlreadyExists = new(
        "User.EmailAlreadyExists",
        "A user with this email already exists");
    
    public static Error InvalidCredentials = new(
        "User.InvalidCredentials",
        "Invalid email or password");
    
    public static Error EmailNotConfirmed = new(
        "User.EmailNotConfirmed",
        "Please confirm your email before logging in");
    
    public static Error AccountLocked = new(
        "User.AccountLocked",
        "Account is locked due to multiple failed login attempts");
}
```

#### Global Exception Handling

```csharp
public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;
    
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        _logger.LogError(exception, 
            "An unhandled exception occurred");
        
        var problemDetails = exception switch
        {
            ValidationException validationException => new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation Error",
                Detail = string.Join(", ", validationException.Errors)
            },
            
            UnauthorizedAccessException => new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Unauthorized",
                Detail = "You are not authorized to perform this action"
            },
            
            _ => new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Server Error",
                Detail = "An unexpected error occurred"
            }
        };
        
        httpContext.Response.StatusCode = problemDetails.Status.Value;
        await httpContext.Response.WriteAsJsonAsync(
            problemDetails, cancellationToken);
        
        return true;
    }
}
```

### Logging con Serilog

#### Configuración

```json
{
  "Serilog": {
    "Using": ["Serilog.Sinks.Console", "Serilog.Sinks.File", "Serilog.Sinks.Seq"],
    "MinimumLevel": {
      "Default": "Information",
      "Override": {
        "Microsoft": "Warning",
        "Microsoft.AspNetCore": "Warning",
        "System": "Warning"
      }
    },
    "WriteTo": [
      {
        "Name": "Console",
        "Args": {
          "outputTemplate": "[{Timestamp:HH:mm:ss} {Level:u3}] [{SourceContext}] {Message:lj}{NewLine}{Exception}"
        }
      },
      {
        "Name": "File",
        "Args": {
          "path": "logs/psikora-.log",
          "rollingInterval": "Day",
          "retainedFileCountLimit": 30,
          "outputTemplate": "[{Timestamp:yyyy-MM-dd HH:mm:ss} {Level:u3}] [{SourceContext}] {Message:lj}{NewLine}{Exception}"
        }
      },
      {
        "Name": "Seq",
        "Args": {
          "serverUrl": "http://seq:80"
        }
      }
    ],
    "Enrich": ["FromLogContext", "WithMachineName", "WithThreadId"]
  }
}
```

#### Uso en Código

```csharp
public class RegisterUserCommandHandler
{
    private readonly ILogger<RegisterUserCommandHandler> _logger;
    
    public async Task<Result<Guid>> Handle(...)
    {
        _logger.LogInformation(
            "Registering new user with email {Email}", 
            command.Email);
        
        try
        {
            // ...
            
            _logger.LogInformation(
                "User {UserId} registered successfully", 
                user.Id);
            
            return Result.Success(user.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, 
                "Error registering user with email {Email}", 
                command.Email);
            
            throw;
        }
    }
}
```

---

## 📊 Monitoreo y Observabilidad

### Seq - Agregación de Logs

**URL:** http://localhost:5341  
**Usuario:** admin  
**Password:** admin123

#### Búsquedas Útiles

```sql
-- Errores en las últimas 24 horas
@Level = 'Error' AND @Timestamp > Now() - 1d

-- Excepciones
@Exception IS NOT NULL

-- Usuario específico
UserId = '3fa85f64-5717-4562-b3fc-2c963f66afa6'

-- Endpoints de autenticación
RequestPath LIKE '/api/auth/%'

-- Logins fallidos
@Message LIKE '%login%' AND @Level = 'Warning'

-- Comandos lentos (> 1 segundo)
ElapsedMs > 1000

-- Por IP
IPAddress = '192.168.1.100'

-- Events de dominio
@Message LIKE '%DomainEvent%'
```

#### Dashboards Recomendados

1. **Authentication Metrics**
   - Login attempts (success/failure)
   - Registration rate
   - 2FA enablement rate
   - Password reset requests

2. **Performance Metrics**
   - Average response time
   - Slow queries (> 1s)
   - Database operation duration
   - Command execution time

3. **Security Metrics**
   - Failed login attempts by IP
   - Account lockouts
   - Suspicious activity events
   - Rate limit violations

### Mailpit - Testing de Emails

**URL:** http://localhost:8025

**Características:**
- 📧 Visualización de todos los emails enviados
- 🔍 Búsqueda y filtrado
- 📱 Vista responsive (HTML/Text)
- 🔗 Testing de enlaces
- 📎 Descarga de attachments

**Emails Enviados:**
- Confirmación de registro
- Reset de contraseña
- Notificación de 2FA habilitado
- Alerta de seguridad
- Cambio de email
- Notificación de login desde nuevo dispositivo

### Health Checks

**Próximamente:**

```csharp
// Health check endpoints
app.MapHealthChecks("/health");
app.MapHealthChecks("/health/ready");
app.MapHealthChecks("/health/live");

// Checks implementados:
// - Database connection
// - Redis connection (si se usa)
// - Email service
// - External APIs (Google OAuth)
```

---

## 🔒 Seguridad

### Mejores Prácticas Implementadas

#### ✅ Password Security
- ✅ Hashing con BCrypt (factor de costo 12)
- ✅ Validación de complejidad (mín 8 caracteres, mayúscula, minúscula, número, especial)
- ✅ No se almacenan passwords en texto plano
- ✅ Validación de contraseñas comprometidas (opcional con Have I Been Pwned)

#### ✅ Token Security
- ✅ JWT con expiración corta (5 minutos)
- ✅ Refresh tokens rotados en cada uso
- ✅ Tokens almacenados hasheados en BD
- ✅ Tokens de confirmación/reset de un solo uso
- ✅ Revocación inmediata de tokens

#### ✅ API Security
- ✅ Rate limiting multinivel (Fixed/Sliding/Token Bucket)
- ✅ User enumeration prevention en todos los endpoints críticos
- ✅ CORS configurado adecuadamente
- ✅ HTTPS enforcement en producción
- ✅ Security headers (HSTS, X-Content-Type-Options, etc.)

#### ✅ Authentication Security
- ✅ Two-factor authentication con TOTP
- ✅ Recovery codes para 2FA
- ✅ Account lockout progresivo
- ✅ Email confirmation obligatoria
- ✅ Session management con device tracking
- ✅ Logout en todos los dispositivos

#### ✅ Data Protection
- ✅ Email confirmation requerida antes de login
- ✅ Tokens temporales con expiración
- ✅ Validación de todos los inputs con FluentValidation
- ✅ Sanitización de datos
- ✅ Prevención de SQL Injection (EF Core parameterizado)
- ✅ Prevención de XSS (encoding automático)

#### ✅ Auditoría
- ✅ Logging estructurado con Serilog
- ✅ Domain events para tracking
- ✅ Timestamps en todas las operaciones
- ✅ Tracking de quién asignó/revocó roles/permisos
- ✅ Historial de sesiones

### Checklist de Seguridad para Producción

- [ ] Cambiar `JwtSettings.SecretKey` por una clave segura (mín. 256 bits)
- [ ] Habilitar HTTPS/TLS en producción
- [ ] Configurar CORS con dominios específicos
- [ ] Habilitar security headers (HSTS, CSP, etc.)
- [ ] Configurar firewall de base de datos
- [ ] Implementar backup automático de BD
- [ ] Configurar alertas de seguridad en Seq
- [ ] Implementar monitoring de performance
- [ ] Configurar log retention policy
- [ ] Implementar IP whitelisting para admin endpoints
- [ ] Habilitar 2FA obligatorio para administradores
- [ ] Configurar Google OAuth con dominio verificado
- [ ] Implementar rate limiting distribuido con Redis
- [ ] Configurar WAF (Web Application Firewall)
- [ ] Implementar DDoS protection

### Próximas Mejoras de Seguridad

- [ ] **IP-based rate limiting** - Límites por dirección IP
- [ ] **Device fingerprinting** - Identificación avanzada de dispositivos
- [ ] **Suspicious activity detection** - ML para detectar comportamiento anómalo
- [ ] **Geolocation-based auth** - Alertas por login desde ubicación inusual
- [ ] **OAuth 2.0 / OpenID Connect** - Más proveedores (Facebook, Microsoft, GitHub)
- [ ] **API key authentication** - Para integraciones M2M
- [ ] **Biometric authentication** - WebAuthn/FIDO2
- [ ] **Session anomaly detection** - Detectar sesiones comprometidas
- [ ] **Advanced RBAC** - Permisos jerárquicos y temporales
- [ ] **Audit trail export** - Exportación de auditoría para compliance

---

## 📝 Licencia

Este proyecto está bajo la **Licencia MIT**.

```
MIT License

Copyright (c) 2024 Psikora

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

Ver el archivo [LICENSE](LICENSE) para más detalles.

---

## 👥 Contribución

¡Las contribuciones son bienvenidas! Por favor sigue estos pasos:

### Proceso de Contribución

1. **Fork** el proyecto
2. **Crea una rama** para tu feature
   ```bash
   git checkout -b feature/AmazingFeature
   ```
3. **Commit** tus cambios siguiendo las convenciones
   ```bash
   git commit -m 'feat: Add amazing feature'
   ```
4. **Push** a la rama
   ```bash
   git push origin feature/AmazingFeature
   ```
5. **Abre un Pull Request** con descripción detallada

### Convenciones de Commits

Seguimos [Conventional Commits](https://www.conventionalcommits.org/):

- `feat:` Nueva característica
- `fix:` Corrección de bug
- `docs:` Cambios en documentación
- `style:` Formato, espacios, etc. (no afecta código)
- `refactor:` Refactorización de código
- `test:` Agregar o modificar tests
- `chore:` Tareas de mantenimiento

### Code Review Guidelines

- ✅ Código sigue las convenciones del proyecto
- ✅ Tests pasando (100%)
- ✅ Sin warnings del compilador
- ✅ Documentación actualizada
- ✅ Sin secrets en el código
- ✅ Performance considerado
- ✅ Seguridad revisada

---

## 📧 Contacto y Soporte

### Proyecto

- **Nombre**: Psikora Backend
- **Repositorio**: [GitHub](https://github.com/your-org/psikora-backend)
- **Documentación**: [Wiki](https://github.com/your-org/psikora-backend/wiki)
- **Issues**: [GitHub Issues](https://github.com/your-org/psikora-backend/issues)

### Comunidad

- **Discord**: [Únete a nuestro servidor](https://discord.gg/psikora)
- **Twitter**: [@PsikoraApp](https://twitter.com/PsikoraApp)
- **Email**: support@psikora.com

### Reportar Vulnerabilidades

Si encuentras una vulnerabilidad de seguridad, por favor **NO** la reportes públicamente. Envía un email a:

📧 **security@psikora.com**

Responderemos dentro de 48 horas.

---

## 🎓 Recursos de Aprendizaje

### Clean Architecture
- [The Clean Architecture (Robert C. Martin)](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html)
- [Clean Architecture: A Craftsman's Guide to Software Structure](https://www.amazon.com/Clean-Architecture-Craftsmans-Software-Structure/dp/0134494164)

### Domain-Driven Design
- [Domain-Driven Design (Eric Evans)](https://www.amazon.com/Domain-Driven-Design-Tackling-Complexity-Software/dp/0321125215)
- [Implementing Domain-Driven Design (Vaughn Vernon)](https://www.amazon.com/Implementing-Domain-Driven-Design-Vaughn-Vernon/dp/0321834577)

### CQRS & Event Sourcing
- [CQRS Pattern (Microsoft)](https://docs.microsoft.com/en-us/azure/architecture/patterns/cqrs)
- [Event Sourcing Pattern](https://martinfowler.com/eaaDev/EventSourcing.html)

### Testing
- [Test Driven Development (Kent Beck)](https://www.amazon.com/Test-Driven-Development-Kent-Beck/dp/0321146530)
- [Unit Testing Principles](https://www.manning.com/books/unit-testing-principles-practices-and-patterns)

---

## 🙏 Agradecimientos

Este proyecto fue construido con el apoyo de:

- **Clean Architecture** principles by Robert C. Martin
- **Domain-Driven Design** concepts by Eric Evans
- **CQRS Pattern** implementation guidance by Greg Young
- **FluentValidation** community
- **Entity Framework Core** team
- **.NET Community** por su constante innovación

Inspirado por proyectos open-source de alta calidad y mejores prácticas de la industria.

---

## 📈 Roadmap

### v1.0 (Actual) ✅
- [x] Autenticación básica completa
- [x] Two-Factor Authentication
- [x] Roles y Permisos (RBAC)
- [x] Autenticación Social (Google)
- [x] Gestión de Sesiones
- [x] Rate Limiting multinivel
- [x] 668 tests pasando

### v1.1 (Q2 2024)
- [ ] OAuth con Facebook y Microsoft
- [ ] WebAuthn/FIDO2 support
- [ ] Advanced session management
- [ ] IP-based rate limiting
- [ ] Device fingerprinting
- [ ] Suspicious activity detection

### v1.2 (Q3 2024)
- [ ] API key authentication
- [ ] Webhooks system
- [ ] Advanced audit logging
- [ ] Export/Import users
- [ ] Multi-tenancy support

### v2.0 (Q4 2024)
- [ ] GraphQL API
- [ ] gRPC endpoints
- [ ] Microservices architecture
- [ ] Event-driven messaging (RabbitMQ/Kafka)
- [ ] Advanced caching (Redis)
- [ ] Distributed tracing

---

<div align="center">

**Desarrollado con ❤️ usando .NET 8 y Clean Architecture**

⭐ **Si te gusta este proyecto, dale una estrella en GitHub** ⭐

[Documentación](https://github.com/your-org/psikora-backend/wiki) • 
[Issues](https://github.com/your-org/psikora-backend/issues) • 
[Changelog](CHANGELOG.md) • 
[Contributing](CONTRIBUTING.md)

</div>

---

**Última actualización:** Marzo 2024  
**Versión:** 1.0.0  
**Licencia:** MIT
