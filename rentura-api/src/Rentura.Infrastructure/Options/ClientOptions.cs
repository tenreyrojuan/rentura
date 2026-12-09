namespace Rentura.Infrastructure.Options;

public sealed class ClientOptions
{
    public const string SectionName = "Client";

    public string Url { get; set; } = string.Empty;
}
