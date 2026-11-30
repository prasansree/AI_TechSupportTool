using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using TechSupportApi.Data;
using Xunit;

namespace TechSupportApi.IntegrationTests;

/// <summary>
/// Hosts the real API in memory against a throwaway pgvector/PostgreSQL 17 container with the
/// real EF migrations applied. Requires Docker.
/// </summary>
public sealed class ApiFixture : IAsyncLifetime
{
    private const string Password = "integration-test";

    private readonly PostgreSqlContainer database = new PostgreSqlBuilder("pgvector/pgvector:pg17")
        .WithDatabase("warehousesystem")
        .WithUsername("admin")
        .WithPassword(Password)
        .Build();

    private WebApplicationFactory<Program>? factory;

    public HttpClient Client { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await database.StartAsync();
        factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            // The duplicate-code test expects a database error; keep its logged stack trace out of the test output.
            builder.ConfigureLogging(logging => logging.ClearProviders());
            builder.UseSetting("ConnectionStrings:WarehouseDatabase", database.GetConnectionString());
            builder.UseSetting("Postgres:Password", Password);
        });
        Client = factory.CreateClient();
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<WarehouseDbContext>().Database.MigrateAsync();
    }

    public async Task WithDbAsync(Func<WarehouseDbContext, Task> action)
    {
        await using var scope = factory!.Services.CreateAsyncScope();
        await action(scope.ServiceProvider.GetRequiredService<WarehouseDbContext>());
    }

    public async Task DisposeAsync()
    {
        Client?.Dispose();
        if (factory is not null)
        {
            await factory.DisposeAsync();
        }
        await database.DisposeAsync();
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFixture>
{
    public const string Name = "api";
}
