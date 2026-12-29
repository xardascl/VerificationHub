using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using VerificationHub.Api.Kyc;
using VerificationHub.BusinessLogic.Abstractions.Interfaces;
using VerificationHub.BusinessLogic.Kyc;
using VerificationHub.Persistence;
using VerificationHub.Persistence.Abstractions;
using VerificationHub.Persistence.Migrations;

namespace VerificationHub.Host;

public static class Program
{
    public static void Main(string[] args)
    {
        using var app = CreateApplication(args);
        app.Run();
    }

    public static WebApplication CreateApplication(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Services.AddScoped<IVerificationCaseService, VerificationCaseService>();
        builder.Services.AddScoped<IVerificationCaseValidator, VerificationCaseValidator>();
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(options =>
            options.SwaggerDoc("v1", new() { Title = "VerificationHub.Api", Version = "1.0" }));
        builder.Services.ConfigureHttpJsonOptions(options =>
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        if (builder.Configuration.GetValue<bool>("Storage:UseInMemory"))
        {
            if (!builder.Environment.IsDevelopment())
                throw new InvalidOperationException("In-memory storage is available only in Development.");
            builder.Services.AddSingleton<IVerificationCaseRepository, InMemoryVerificationCaseRepository>();
        }
        else
        {
            builder.Services.AddDbContext<VerificationDbContext>(options =>
            {
                var connectionString = builder.Configuration.GetConnectionString("VerificationHub")
                    ?? throw new InvalidOperationException("ConnectionStrings:VerificationHub is required.");
                options.UseNpgsql(connectionString, postgres => postgres.MigrationsAssembly(typeof(MigrationsAssembly).Assembly.FullName));
            });
            builder.Services.AddScoped<IVerificationCaseRepository, PostgresVerificationCaseRepository>();
        }

        var app = builder.Build();
        if (app.Configuration.GetValue<bool>("Database:ApplyMigrations") &&
            !app.Configuration.GetValue<bool>("Storage:UseInMemory"))
        {
            using var scope = app.Services.CreateScope();
            scope.ServiceProvider.GetRequiredService<VerificationDbContext>().Database.Migrate();
        }

        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        app.MapGet("/health", () => Results.Ok(new { status = "healthy" }))
            .WithTags("VerificationHub.Api");
        VerificationCaseEndpoints.Map(app);
        return app;
    }
}
