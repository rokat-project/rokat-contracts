namespace Rokat.Contracts.Bots;

/// <summary>Describes implemented bot protocols and selects the newest version shared by both peers.</summary>
public static class BotApiVersions
{
    public static IReadOnlyList<int> Supported { get; } = Array.AsReadOnly([1]);

    public static bool IsValid(IReadOnlyList<int>? versions) => versions is { Count: > 0 and <= 32 } &&
        versions.All(version => version > 0) && versions.Distinct().Count() == versions.Count;

    public static int? Select(IReadOnlyList<int>? first, IReadOnlyList<int>? second) =>
        IsValid(first) && IsValid(second)
            ? first!.Intersect(second!).OrderDescending().Select(version => (int?)version).FirstOrDefault()
            : null;
}
