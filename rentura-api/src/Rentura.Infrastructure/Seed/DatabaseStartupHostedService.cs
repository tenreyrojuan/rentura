using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Rentura.Infrastructure.Options;
using Rentura.Persistence;

namespace Rentura.Infrastructure.Seed;

internal sealed class DatabaseStartupHostedService : IHostedService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IHostEnvironment _environment;
    private readonly IOptions<DatabaseOptions> _databaseOptions;
    private readonly IOptions<SeedOptions> _seedOptions;
    private readonly ILogger<DatabaseStartupHostedService> _logger;

    public DatabaseStartupHostedService(
        IServiceScopeFactory scopeFactory,
        IHostEnvironment environment,
        IOptions<DatabaseOptions> databaseOptions,
        IOptions<SeedOptions> seedOptions,
        ILogger<DatabaseStartupHostedService> logger)
    {
        ArgumentNullException.ThrowIfNull(scopeFactory);
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentNullException.ThrowIfNull(databaseOptions);
        ArgumentNullException.ThrowIfNull(seedOptions);
        ArgumentNullException.ThrowIfNull(logger);

        _scopeFactory = scopeFactory;
        _environment = environment;
        _databaseOptions = databaseOptions;
        _seedOptions = seedOptions;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var shouldMigrate = _databaseOptions.Value.ApplyMigrationsOnStartup;
        var shouldSeed = _seedOptions.Value.Enabled &&
                         (_environment.IsDevelopment() || _seedOptions.Value.AllowInNonDevelopment);

        if (!shouldMigrate && !shouldSeed)
        {
            return;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<RenturaDbContext>();

        if (shouldMigrate && dbContext.Database.IsRelational())
        {
            _logger.LogInformation("Aplicando migraciones de base de datos al iniciar ({Environment}).", _environment.EnvironmentName);
            await dbContext.Database.MigrateAsync(cancellationToken);
        }

        if (shouldSeed)
        {
            var seeder = scope.ServiceProvider.GetRequiredService<DemoDataSeeder>();
            await seeder.SeedAsync(cancellationToken);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
