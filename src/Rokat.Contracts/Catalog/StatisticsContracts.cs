using System.Text.Json.Serialization;

namespace Rokat.Contracts.Catalog;

/// <summary>First-setup receipts go to the official site independently of optional listing publication.</summary>
public static class InstallationEndpoint
{
    public const string Url = "https://rokat.net/api/statistics/installations";
}

public sealed record ClientInstallation(Guid EventId, string Version, string Platform, string Architecture,
    string Language, string SetupDuration, string GpuVendor, string CpuClass, string MemoryClass, string DisplayClass,
    string ScaleClass, string HardwareH264, string HardwareAv1, string ConnectionResult, string ConnectionInput)
{
    public string Product => "client";
}

public sealed record ServerInstallation(Guid EventId, string Version, string Platform, string Architecture,
    string Language, string SetupDuration, string Deployment, string Database, string CpuClass, string MemoryClass)
{
    public string Product => "server";
}

public sealed record SiteAction(string Action,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Kind = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Value = null);

public sealed record SiteTotals(long ClientInstallations, long ServerInstallations, long Servers, long Bots);
