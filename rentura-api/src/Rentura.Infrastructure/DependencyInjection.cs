using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Rentura.Application.Abstractions;
using Rentura.Infrastructure.Email;
using Rentura.Infrastructure.Options;
using Rentura.Infrastructure.Seed;

namespace Rentura.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);

        RegisterOptions(services, configuration);
        RegisterAdapters(services);
        RegisterEmailStrategy(services, configuration, environment);
        RegisterDatabaseStartup(services);

        return services;
    }

    private static void RegisterOptions(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<JwtOptions>, JwtOptionsValidator>();

        services.AddOptions<SmtpOptions>()
            .Bind(configuration.GetSection(SmtpOptions.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<SmtpOptions>, SmtpOptionsValidator>();

        services.AddOptions<SeedOptions>()
            .Bind(configuration.GetSection(SeedOptions.SectionName))
            .ValidateOnStart();

        services.AddOptions<DatabaseOptions>()
            .Bind(configuration.GetSection(DatabaseOptions.SectionName))
            .ValidateOnStart();

        services.AddOptions<ClientOptions>()
            .Bind(configuration.GetSection(ClientOptions.SectionName))
            .ValidateOnStart();
    }

    private static void RegisterAdapters(IServiceCollection services)
    {
        services.Scan(scan => scan
            .FromAssemblyOf<JwtOptions>()
            .AddClasses(
                classes => classes.Where(type =>
                    type.IsClass &&
                    !type.IsAbstract &&
                    type.GetInterfaces().Any(iface =>
                        iface.Name.Equals($"I{type.Name}", StringComparison.Ordinal))),
                publicOnly: false)
            .AsMatchingInterface()
            .WithSingletonLifetime()
            .AddClasses(
                classes => classes.AssignableToAny(
                    typeof(IAccessTokenIssuer),
                    typeof(IRefreshTokenGenerator),
                    typeof(IPasswordHasher),
                    typeof(ITokenHasher)),
                publicOnly: false)
            .AsImplementedInterfaces()
            .WithSingletonLifetime());
    }

    private static void RegisterEmailStrategy(
        IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var smtpHost = configuration.GetSection(SmtpOptions.SectionName)[nameof(SmtpOptions.Host)];

        if (!string.IsNullOrWhiteSpace(smtpHost))
        {
            services.AddScoped<IEmailSender, SmtpEmailSender>();
            return;
        }

        if (environment.IsDevelopment())
        {
            services.AddScoped<IEmailSender, DevelopmentLogEmailSender>();
            return;
        }

        services.AddScoped<IEmailSender, SmtpEmailSender>();
    }

    private static void RegisterDatabaseStartup(IServiceCollection services)
    {
        services.AddScoped<DemoDataSeeder>();
        services.AddHostedService<DatabaseStartupHostedService>();
    }
}
