using Microsoft.EntityFrameworkCore;
using TemplateProject.Infrastructure.Persistence.Context;

namespace TemplateProjectApi.Common.Extensions
{
    public static class MigrationExtensions
    {
        public static void AppliMigrations(this IApplicationBuilder app)
        {
            using IServiceScope scope = app.ApplicationServices.CreateScope();

            using ApplicationDbContext dbContext =
                scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            dbContext.Database.Migrate();
        }
    }
}
