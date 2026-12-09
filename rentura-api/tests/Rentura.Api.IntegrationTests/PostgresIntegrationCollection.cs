namespace Rentura.Api.IntegrationTests;

[CollectionDefinition(Name)]
public sealed class PostgresIntegrationCollection : ICollectionFixture<PostgresIntegrationFixture>
{
    public const string Name = "PostgresIntegration";
}
