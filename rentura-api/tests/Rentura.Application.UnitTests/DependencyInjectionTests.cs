using Microsoft.Extensions.DependencyInjection;
using Rentura.Application.Abstractions.Messaging;
using Rentura.SharedKernel;

namespace Rentura.Application.UnitTests;

public sealed class DependencyInjectionTests
{
    [Fact]
    public void AddApplication_WhenNoHandlersRegistered_ShouldSucceedWithoutThrowing()
    {
        var services = new ServiceCollection();
        services.AddLogging();

        services.AddApplication();

        using var provider = services.BuildServiceProvider();
        Assert.NotNull(provider);
    }

    [Fact]
    public async Task ApplyLoggingDecorators_WhenHandlersRegistered_ShouldWrapAllHandlerTypes()
    {
        var services = new ServiceCollection();
        services.AddLogging();

        services.AddScoped<ICommandHandler<SampleCommand>, SampleCommandHandler>();
        services.AddScoped<ICommandHandler<SampleCommandWithResponse, string>, SampleCommandWithResponseHandler>();
        services.AddScoped<IQueryHandler<SampleQuery, int>, SampleQueryHandler>();

        services.AddApplication();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var commandHandler = scope.ServiceProvider.GetRequiredService<ICommandHandler<SampleCommand>>();
        var commandWithResponseHandler = scope.ServiceProvider
            .GetRequiredService<ICommandHandler<SampleCommandWithResponse, string>>();
        var queryHandler = scope.ServiceProvider.GetRequiredService<IQueryHandler<SampleQuery, int>>();

        Assert.IsType<LoggingCommandHandlerDecorator<SampleCommand>>(commandHandler);
        Assert.IsType<LoggingCommandHandlerDecorator<SampleCommandWithResponse, string>>(commandWithResponseHandler);
        Assert.IsType<LoggingQueryHandlerDecorator<SampleQuery, int>>(queryHandler);

        var commandResult = await commandHandler.Handle(new SampleCommand(), CancellationToken.None);
        var responseResult = await commandWithResponseHandler.Handle(
            new SampleCommandWithResponse("hola"),
            CancellationToken.None);
        var queryResult = await queryHandler.Handle(new SampleQuery(21), CancellationToken.None);

        Assert.True(commandResult.IsSuccess);
        Assert.Equal("hola", responseResult.Value);
        Assert.Equal(42, queryResult.Value);
    }

    private sealed record SampleCommand : ICommand;

    private sealed record SampleCommandWithResponse(string Value) : ICommand<string>;

    private sealed record SampleQuery(int Input) : IQuery<int>;

    private sealed class SampleCommandHandler : ICommandHandler<SampleCommand>
    {
        public Task<Result> Handle(SampleCommand command, CancellationToken cancellationToken) =>
            Task.FromResult(Result.Success());
    }

    private sealed class SampleCommandWithResponseHandler
        : ICommandHandler<SampleCommandWithResponse, string>
    {
        public Task<Result<string>> Handle(
            SampleCommandWithResponse command,
            CancellationToken cancellationToken) =>
            Task.FromResult(Result.Success(command.Value));
    }

    private sealed class SampleQueryHandler : IQueryHandler<SampleQuery, int>
    {
        public Task<Result<int>> Handle(SampleQuery query, CancellationToken cancellationToken) =>
            Task.FromResult(Result.Success(query.Input * 2));
    }
}
