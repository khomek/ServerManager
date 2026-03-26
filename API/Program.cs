using Microsoft.EntityFrameworkCore;
using ServerManager.API.BackgroundServices;
using ServerManager.Application.Services;
using ServerManager.Infrastructure.DbContext;
using ServerManager.Infrastructure.Repositories;

namespace ServerPool.API;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Add services to the container.
        builder.Services.AddControllers();
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen();

        // Configure Database
        var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
        builder.Services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(connectionString));

        // Register repositories
        builder.Services.AddScoped<IServerRepository, ServerRepository>();

        // Register services
        builder.Services.AddScoped<IServerService, ServerService>();

        // Register background services
        builder.Services.AddHostedService<ServerMaintenanceService>();

        // Add logging
        builder.Services.AddLogging(logging =>
        {
            logging.AddConsole();
            logging.AddDebug();
        });

        var app = builder.Build();

        // Configure the HTTP request pipeline.
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        app.UseHttpsRedirection();
        app.UseAuthorization();
        app.MapControllers();

        // Ensure database is created
        using (var scope = app.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            dbContext.Database.Migrate();
        }

        app.Run();
    }
}