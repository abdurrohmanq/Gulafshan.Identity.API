namespace Gulafshan.Identity.Infrastructure.Settings;

public sealed class GoogleSettings
{
    public const string SectionName = "Google";

    public string ClientId { get; init; } = string.Empty;
}
