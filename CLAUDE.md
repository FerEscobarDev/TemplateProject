# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Commands

### Build and Run
- `dotnet build TemplateProject.sln` - Build the entire solution
- `dotnet run --project src/Presentation/TemplateProjectApi` - Run the API project
- `docker compose up` - Run the application with Docker

### Database Operations
- `migrate-dev.bat` (Windows) or `./migrate-dev.sh` (Linux/Mac) - Run database migrations for development
- `update-db.bat` (Windows) or `./update-db.sh` (Linux/Mac) - Update database schema
- Entity Framework migrations are managed through standard dotnet ef commands

### Testing and Quality
- No specific test commands found in the codebase - verify with the team if testing framework is configured

## Architecture

This is a .NET 8 web API following Clean Architecture principles with the following layers:

### Project Structure
- **src/Presentation/TemplateProjectApi** - Web API layer with controllers and configuration
- **src/Application** - Application layer containing business logic, commands, queries, and validation
- **src/Domain** - Core business entities and domain logic
- **src/Infrastructure** - Data access, external services, and infrastructure concerns
- **src/SharedKernel** - Common utilities and shared components

### Key Architectural Patterns

#### CQRS with Decorators
- Commands and queries are separated using `ICommandHandler<T>` and `IQueryHandler<T,U>` interfaces
- Automatic registration using Scrutor assembly scanning
- Validation decorator pattern wraps command handlers for automatic validation using FluentValidation
- Result pattern for consistent error handling across all operations

#### Domain-Driven Design (DDD)
- **Rich Domain Model**: Entities with encapsulated business logic and behavior
- **Value Objects**: Email, UserName, PersonName with built-in validation
- **Domain Events**: UserRegisteredDomainEvent, UserEmailConfirmedDomainEvent, UserTwoFactorEnabledDomainEvent
- **Aggregate Roots**: User as bounded context with invariant protection
- **Domain Services**: UserDomainService for complex business operations requiring collaboration
- **Specifications Pattern**: Reusable and composable query criteria (ActiveUsersSpecification, etc.)

#### Authentication & Authorization
- JWT Bearer authentication configured in Infrastructure layer
- Two-factor authentication support using OTP.NET library
- User management with email confirmation and password reset flows

#### Database
- PostgreSQL with Entity Framework Core 8.0
- Snake case naming convention for database objects
- Migrations managed through standard EF Core tooling
- Entity configurations separated using IEntityTypeConfiguration<T>

#### Dependency Injection
- Central package management using Directory.Packages.props
- Layer-specific dependency injection in each project's DependencyInjection.cs
- Service registration using extension methods (AddApplication, AddInfrastructure)
- Domain services registered in Infrastructure layer

### Domain Architecture

#### Entities and Aggregates
- **User** (Aggregate Root): Rich entity with business behavior
  - Factory methods for creation with validation
  - Business methods: ConfirmEmail(), EnableTwoFactor(), Deactivate(), etc.
  - Encapsulated collections for RefreshTokens
  - Domain events for state changes

#### Value Objects
- **Email**: Email validation, normalization, and immutability
- **UserName**: Username validation with regex patterns
- **PersonName**: First and last name combination with validation

#### Domain Services
- **UserDomainService**: Complex user operations requiring external dependencies
- **IUserUniquenessChecker**: Interface for verifying email/username uniqueness

#### Specifications
- **UserSpecifications**: Predefined query criteria
- **Composition Support**: AND, OR, NOT operators for complex queries
- **Common Patterns**: ActiveAndConfirmed, CanLogin, ReadyForTwoFactor

#### Domain Event Handlers
- **IDomainEventHandler<T>**: Generic interface for handling domain events
- **UserRegisteredDomainEventHandler**: Automatically sends email confirmation when users register
- **UserEmailConfirmedDomainEventHandler**: Logs email confirmation events for analytics
- **UserTwoFactorEnabledDomainEventHandler**: Sends security notifications when 2FA is enabled
- **Automatic Dispatching**: Events are automatically dispatched after successful database transactions
- **Error Handling**: Domain event failures don't affect main transaction flow
- **Service Registration**: Automatic registration using Scrutor assembly scanning

### Domain Features
- **Users**: Rich domain model with business behavior and invariants
- **Auth**: JWT-based authentication with refresh tokens and 2FA
- **RefreshTokens**: Token management for authentication persistence

### Configuration
- Development settings in appsettings.Development.json
- JWT settings configured for issuer, audience, and secret key
- Docker support with multi-stage Dockerfile targeting Linux containers

### Email Services
- Configured email service for authentication flows (confirmation, password reset)
- AuthEmailSender handles authentication-related email communications

## Development Notes

- The project uses nullable reference types and implicit usings (enabled in project files)
- Global exception handling implemented via GlobalExceptionHandler
- Swagger integration with authentication support for API documentation
- Automatic migration application in development environment (Program.cs line 23)

### Domain Model Guidelines
- **Always use factory methods** for entity creation (e.g., `User.Create()`)
- **Encapsulate business logic** in domain entities and services
- **Use value objects** instead of primitive types for domain concepts
- **Raise domain events** for significant business state changes
- **Apply specifications** for complex query logic instead of repository methods
- **Protect invariants** through aggregate boundaries and private setters

### Working with the Rich Domain Model
- **Creating Users**: Use `UserDomainService.CreateUserAsync()` for new user registration
- **Domain Events**: Events are automatically raised and can be handled for side effects
  - `UserRegisteredDomainEvent`: Automatically triggers email confirmation sending
  - `UserEmailConfirmedDomainEvent`: Logs confirmation events for analytics
  - `UserTwoFactorEnabledDomainEvent`: Sends security notification emails
  - Events are dispatched automatically after `SaveChangesAsync()` completes successfully
- **Specifications**: Compose queries using `ActiveUsersSpecification & ConfirmedEmailUsersSpecification`
- **Value Objects**: Create using factory methods like `Email.Create("user@example.com")`
- **Business Operations**: Use entity methods like `user.ConfirmEmail()` instead of direct property updates
- Se debe levantar los contenedores docker para que se pueda acceder a la base de datos antes de crear migraciones