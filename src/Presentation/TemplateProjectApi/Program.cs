using TemplateProject.Application;
using TemplateProject.Infrastructure;
using TemplateProject.Infrastructure.Middleware;
using TemplateProjectApi.Common.Extensions;
using TemplateProjectApi.Infrastructure;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, configuration) =>
{
    configuration.ReadFrom.Configuration(context.Configuration);
});

builder.Services.AddApplication(builder.Configuration)
    .AddInfrastructure(builder.Configuration);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGenWithAuth();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.AppliMigrations();
}

app.UseHttpsRedirection();

app.UseExceptionHandler();

// Rate limiting middleware (before authentication to protect auth endpoints)
app.UseMiddleware<RateLimitingMiddleware>();

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();

// Make Program class accessible to integration tests
public partial class Program { }
