# .NET 8 Clean Architecture Template

[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4)](https://dotnet.microsoft.com/)
[![PostgreSQL](https://img.shields.io/badge/PostgreSQL-15+-336791)](https://www.postgresql.org/)
[![Docker](https://img.shields.io/badge/Docker-Compose-2496ED)](https://www.docker.com/)
[![License](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)

A production-ready .NET 8 template implementing Clean Architecture, Domain-Driven Design (DDD), and CQRS patterns. This template provides a solid foundation for building enterprise-grade RESTful APIs with authentication, authorization, and comprehensive testing.

## 📋 Table of Contents

- [Features](#-features)
- [Getting Started](#-getting-started)
- [Project Structure](#-project-structure)
- [Customization Guide](#-customization-guide)
- [Architecture Overview](#-architecture-overview)
- [Development](#-development)
- [Testing](#-testing)
- [Deployment](#-deployment)

## ✨ Features

### Core Architecture
- **Clean Architecture** with clear separation of concerns
- **Domain-Driven Design (DDD)** with rich domain models
- **CQRS Pattern** with command and query handlers
- **Decorator Pattern** for cross-cutting concerns (validation, logging)
- **Specification Pattern** for reusable query logic
- **Result Pattern** for consistent error handling

### Authentication & Security
- JWT-based authentication with access and refresh tokens
- Two-Factor Authentication (2FA) with TOTP
- Email confirmation and password reset flows
- OAuth integration (Google)
- Session management with device tracking
- Rate limiting with multiple algorithms
- Account lockout protection

### Authorization
- Role-Based Access Control (RBAC)
- Granular permissions system
- System roles protection
- Permission inheritance

### Infrastructure
- PostgreSQL database with Entity Framework Core 8.0
- Docker and Docker Compose support
- Serilog logging with Seq integration
- Email service (SMTP with Mailpit for development)
- Automated domain event dispatching

### Testing
- Comprehensive unit test suite
- Integration tests setup
- Test fixtures and builders
- In-memory database for testing

## 🚀 Getting Started

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Docker Desktop](https://www.docker.com/products/docker-desktop) (for containerized development)
- [PostgreSQL 15+](https://www.postgresql.org/download/) (if running without Docker)

### Quick Start with Docker

1. **Clone or copy this template:**
   ```bash
   # Option 1: Clone from repository
   git clone [your-template-repo-url]
   cd [project-name]

   # Option 2: Download and extract the template files
   ```

2. **Customize the template** (see [Customization Guide](#-customization-guide))

3. **Start the application:**
   ```bash
   docker compose up
   ```

4. **Access the services:**
   - API: http://localhost:8000
   - API Swagger: http://localhost:8000/swagger
   - Mailpit (Email testing): http://localhost:8025
   - Seq (Logging): http://localhost:5341

### Quick Start without Docker

1. **Update connection string** in `src/Presentation/TemplateProjectApi/appsettings.Development.json`:
   ```json
   "ConnectionStrings": {
     "DefaultConnection": "Host=localhost;Port=5432;Database=YourDbName;Username=youruser;Password=yourpassword"
   }
   ```

2. **Run migrations:**
   ```bash
   # Windows
   .\migrate-dev.bat InitialMigration
   .\update-db.bat

   # Linux/Mac
   ./migrate-dev.sh InitialMigration
   ./update-db.sh
   ```

3. **Run the application:**
   ```bash
   dotnet run --project src/Presentation/TemplateProjectApi
   ```

## 📁 Project Structure

```
├── src/
│   ├── Presentation/
│   │   └── TemplateProjectApi/          # Web API layer
│   │       ├── Controllers/             # API endpoints
│   │       ├── Middleware/              # Custom middleware
│   │       ├── Extensions/              # Service extensions
│   │       └── Program.cs               # Application entry point
│   ├── Application/                     # Application logic
│   │   ├── Commands/                    # CQRS commands
│   │   ├── Queries/                     # CQRS queries
│   │   ├── Validators/                  # FluentValidation validators
│   │   ├── Decorators/                  # Command/Query decorators
│   │   └── DomainEventHandlers/         # Domain event handlers
│   ├── Domain/                          # Core business logic
│   │   ├── Entities/                    # Domain entities
│   │   ├── ValueObjects/                # Value objects
│   │   ├── Services/                    # Domain services
│   │   ├── Specifications/              # Query specifications
│   │   └── Events/                      # Domain events
│   ├── Infrastructure/                  # External concerns
│   │   ├── Persistence/                 # EF Core DbContext
│   │   ├── Repositories/                # Repository implementations
│   │   ├── Services/                    # Infrastructure services
│   │   └── Migrations/                  # EF Core migrations
│   └── SharedKernel/                    # Shared utilities
│       └── TemplateProject.SharedKernel/
│           ├── Abstractions/            # Common interfaces
│           ├── Results/                 # Result pattern
│           └── Utilities/               # Helper classes
├── tests/
│   ├── TemplateProject.Domain.UnitTests/
│   ├── TemplateProject.Application.UnitTests/
│   ├── TemplateProject.Infrastructure.UnitTests/
│   └── TemplateProject.Integration.Tests/
├── docker-compose.yml                   # Docker services configuration
├── TemplateProject.sln                  # Solution file
└── README.md                            # This file
```

## 🎨 Customization Guide

### Step 1: Rename the Project

The template uses `TemplateProject` as a placeholder. Replace it with your project name:

#### Option A: Manual Search and Replace

1. **Search and replace in all files:**
   - Find: `TemplateProject`
   - Replace with: `YourProjectName`

2. **Rename solution file:**
   - From: `TemplateProject.sln`
   - To: `YourProjectName.sln`

3. **Rename .csproj files:**
   - `src/Presentation/TemplateProjectApi/TemplateProjectApi.csproj` → `YourProjectNameApi.csproj`
   - `src/Application/TemplateProject.Application.csproj` → `YourProjectName.Application.csproj`
   - And so on for other projects...

4. **Rename folders:**
   - Rename all folders containing `TemplateProject` to use your project name

#### Option B: Using PowerShell Script (Windows)

```powershell
# Replace-ProjectName.ps1
$oldName = "TemplateProject"
$newName = "YourProjectName"

# Replace in file contents
Get-ChildItem -Recurse -File |
    Where-Object { $_.Extension -match '\.(cs|csproj|sln|json|md|yml|bat|sh)$' } |
    ForEach-Object {
        (Get-Content $_.FullName) -replace $oldName, $newName | Set-Content $_.FullName
    }

# Rename files and folders
Get-ChildItem -Recurse -Depth 10 |
    Where-Object { $_.Name -like "*$oldName*" } |
    Sort-Object -Property FullName -Descending |
    ForEach-Object {
        Rename-Item -Path $_.FullName -NewName ($_.Name -replace $oldName, $newName)
    }
```

### Step 2: Configure Settings

1. **Update `appsettings.Development.json`:**
   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Host=your_db_host;Port=5432;Database=YourDbName;..."
     },
     "JwtSettings": {
       "SecretKey": "your-secure-secret-key-minimum-32-characters-long",
       "Issuer": "your_app_name_api",
       "Audience": "your_app_users"
     },
     "EmailSettings": {
       "SenderName": "Your App Name",
       "SenderEmail": "noreply@yourdomain.com"
     },
     "AppName": "YourAppName"
   }
   ```

2. **Update `docker-compose.yml`:**
   - Replace service names
   - Update database name
   - Configure environment variables

### Step 3: Customize Domain Model

The template includes a User authentication domain as an example. You can:

1. **Keep the authentication system** and add your own domain entities
2. **Modify the User entity** to fit your needs
3. **Remove example code** and start fresh with your domain

Example of adding a new domain entity:

```csharp
// src/Domain/Products/Product.cs
public class Product : AggregateRoot
{
    public ProductId Id { get; private set; }
    public string Name { get; private set; }
    public decimal Price { get; private set; }

    private Product() { } // EF Core

    public static Result<Product> Create(string name, decimal price)
    {
        // Validation and business logic
        return Result<Product>.Success(new Product
        {
            Id = ProductId.Create(),
            Name = name,
            Price = price
        });
    }
}
```

### Step 4: Create Your First Migration

```bash
# Windows
.\migrate-dev.bat InitialMigration
.\update-db.bat

# Linux/Mac
./migrate-dev.sh InitialMigration
./update-db.sh
```

## 🏗 Architecture Overview

### Clean Architecture Layers

```
┌─────────────────────────────────────┐
│   Presentation (API Controllers)    │
├─────────────────────────────────────┤
│   Application (Use Cases/CQRS)      │
├─────────────────────────────────────┤
│   Domain (Business Logic)           │
├─────────────────────────────────────┤
│   Infrastructure (Data/External)    │
└─────────────────────────────────────┘
```

**Dependency Rule:** Inner layers never depend on outer layers.

### Key Patterns

#### CQRS (Command Query Responsibility Segregation)

```csharp
// Command
public record CreateProductCommand(string Name, decimal Price) : ICommand<ProductId>;

// Command Handler
public class CreateProductCommandHandler : ICommandHandler<CreateProductCommand, ProductId>
{
    public async Task<Result<ProductId>> Handle(CreateProductCommand command)
    {
        // Business logic
    }
}

// Query
public record GetProductByIdQuery(ProductId Id) : IQuery<ProductDto>;

// Query Handler
public class GetProductByIdQueryHandler : IQueryHandler<GetProductByIdQuery, ProductDto>
{
    public async Task<Result<ProductDto>> Handle(GetProductByIdQuery query)
    {
        // Query logic
    }
}
```

#### Domain Events

```csharp
// Domain Event
public record ProductCreatedDomainEvent(ProductId ProductId, string Name) : IDomainEvent;

// Event Handler
public class ProductCreatedDomainEventHandler : IDomainEventHandler<ProductCreatedDomainEvent>
{
    public async Task Handle(ProductCreatedDomainEvent domainEvent)
    {
        // Side effects (send email, update cache, etc.)
    }
}
```

#### Specifications

```csharp
// Specification
public class ActiveProductsSpecification : Specification<Product>
{
    public override Expression<Func<Product, bool>> ToExpression()
    {
        return product => product.IsActive;
    }
}

// Usage
var activeProducts = await repository.FindAsync(new ActiveProductsSpecification());
```

## 💻 Development

### Running Tests

```bash
# Run all tests
dotnet test

# Run specific test project
dotnet test tests/TemplateProject.Domain.UnitTests

# Run with coverage
dotnet test /p:CollectCoverage=true
```

### Adding a New Feature

1. **Create Domain Entity** (if needed) in `src/Domain/`
2. **Create Command/Query** in `src/Application/`
3. **Create Handler** with business logic
4. **Create Validator** using FluentValidation
5. **Create Controller Endpoint** in `src/Presentation/TemplateProjectApi/Controllers/`
6. **Write Tests** for all layers

### Database Migrations

```bash
# Create new migration
.\migrate-dev.bat MigrationName        # Windows
./migrate-dev.sh MigrationName         # Linux/Mac

# Apply migrations
.\update-db.bat                        # Windows
./update-db.sh                         # Linux/Mac

# Remove last migration
dotnet ef migrations remove --project src/Infrastructure --startup-project src/Presentation/TemplateProjectApi
```

## 🧪 Testing

The template includes comprehensive test coverage:

- **Unit Tests:** Test individual components in isolation
- **Integration Tests:** Test complete workflows with database
- **Test Fixtures:** Reusable test data builders
- **In-Memory Database:** Fast integration tests

Example test:

```csharp
[Fact]
public async Task CreateProduct_WithValidData_ShouldSucceed()
{
    // Arrange
    var command = new CreateProductCommand("Test Product", 99.99m);
    var handler = new CreateProductCommandHandler(_repository);

    // Act
    var result = await handler.Handle(command);

    // Assert
    result.IsSuccess.Should().BeTrue();
    result.Value.Should().NotBeNull();
}
```

## 🚀 Deployment

### Docker Production Build

```bash
docker build -t yourapp-api:latest -f src/Presentation/TemplateProjectApi/Dockerfile .
docker push yourapp-api:latest
```

### Environment Variables

Set these environment variables in production:

```bash
DB_CONNECTION=Host=prod-db;Port=5432;Database=yourdb;Username=user;Password=pass
JWT__SECRETKEY=your-production-secret-key-minimum-64-characters
JWT__ISSUER=your_api
JWT__AUDIENCE=your_users
EmailSettings__Host=smtp.gmail.com
EmailSettings__Port=587
EmailSettings__Username=your@email.com
EmailSettings__Password=yourpassword
```

## 📚 Additional Resources

- **Original README:** See `README.original.md` for the full feature documentation
- **CLAUDE.md:** Development guidelines for AI-assisted development
- **Architecture Documentation:** See `/docs` folder (if available)

## 📄 License

This template is available under the MIT License. See LICENSE file for details.

## 🤝 Contributing

Contributions are welcome! Please follow these steps:

1. Fork the repository
2. Create a feature branch
3. Make your changes
4. Add/update tests
5. Submit a pull request

## 💡 Tips

- Start with the example User domain to understand the patterns
- Use the Result pattern for consistent error handling
- Keep domain logic in entities and domain services
- Use specifications for complex queries
- Write tests first (TDD approach)
- Run migrations before starting development

## 🆘 Troubleshooting

### Docker Issues

```bash
# Clean rebuild
docker compose down -v
docker compose up --build
```

### Database Issues

```bash
# Reset database
dotnet ef database drop --project src/Infrastructure --startup-project src/Presentation/TemplateProjectApi
.\update-db.bat
```

### Build Issues

```bash
# Clean and rebuild
dotnet clean
dotnet build
```

---

**Happy Coding!** 🎉

For questions or issues, please open an issue in the repository.
