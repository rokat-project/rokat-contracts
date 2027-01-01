using System.Numerics;

namespace Rokat.Contracts.Security;

public readonly record struct HardwareMatchResult(
    bool IsMatch,
    int MatchingComponents,
    int ComparedComponents);

/// <summary>Нормализует компоненты устройства и сопоставляет отпечатки с допуском одного отличия.</summary>
public static class HardwareFingerprintPolicy
{
    private static readonly HardwareComponentKind[] OrderedKinds =
    [
        HardwareComponentKind.CpuId, HardwareComponentKind.BiosUuid, HardwareComponentKind.BaseboardSerial,
        HardwareComponentKind.TpmId, HardwareComponentKind.PhysicalDiskSerial, HardwareComponentKind.MemorySerial
    ];

    private static readonly HashSet<string> UnavailableValues =
    [
        with(StringComparer.Ordinal),
        "UNKNOWN", "UNKNOW", "NONE", "NULL", "NA", "NOTAVAILABLE", "NOTPRESENT", "NOTSET", "UNAVAILABLE",
        "UNSPECIFIED", "UNDEFINED", "INVALID", "EMPTY", "ERROR",
        "DEFAULT", "DEFAULTSTRING", "SYSTEMSERIALNUMBER", "CHASSISSERIALNUMBER", "BASEBOARDSERIALNUMBER",
        "TOBEFILLEDBYOEM", "FILLEDBYOEM", "OEM", "NOTAPPLICABLE", "NOTSPECIFIED", "NOTPROVIDED",
        "NOBADMEMORY", "NOMEMORY", "NODISK", "NOHARDDRIVE", "NOSERIAL", "NOSERIALNUMBER",
        "MEMORY", "MEMORYMODULE", "RAM", "DISK", "HARDDISK",
        "PHYSICALDISK", "SERIAL", "SERIALNUMBER", "SERIALNO",
        "0123456789", "0123456789ABCDEF", "123456789", "1234567890",
        "03000200040005000006000700080009"
    ];

    public static IReadOnlyList<HardwareComponentKind> Kinds { get; } = Array.AsReadOnly(OrderedKinds);
    public const int AllComponentsMask = 63;
    public static bool IsSupported(HardwareComponentKind kind) => Array.IndexOf(OrderedKinds, kind) >= 0;

    public static HardwareComponentKind ParseKind(string? name) => Compact(name) switch
    {
        "CPUID" or "PROCESSORID" or "CPU" => HardwareComponentKind.CpuId,
        "BIOSUUID" or "UUID" or "SYSTEMUUID" => HardwareComponentKind.BiosUuid,
        "BASEBOARDSERIAL" or "MOTHERBOARDSERIAL" => HardwareComponentKind.BaseboardSerial,
        "TPMID" or "TPM" or "TPMENDORSEMENTKEY" => HardwareComponentKind.TpmId,
        "PHYSICALDISKSERIAL" or "DISKSERIAL" or "PHYSICALDISK" or "DISK" => HardwareComponentKind.PhysicalDiskSerial,
        "MEMORYSERIAL" or "PHYSICALMEMORYSERIAL" or "RAMSERIAL" or "MEMORY" or "RAM" =>
            HardwareComponentKind.MemorySerial,
        _ => HardwareComponentKind.Unknown
    };

    public static string WireName(HardwareComponentKind kind) => kind switch
    {
        HardwareComponentKind.CpuId => "cpu_id",
        HardwareComponentKind.BiosUuid => "bios_uuid",
        HardwareComponentKind.BaseboardSerial => "baseboard_serial",
        HardwareComponentKind.TpmId => "tpm_id",
        HardwareComponentKind.PhysicalDiskSerial => "disk_serial",
        HardwareComponentKind.MemorySerial => "memory_serial",
        _ => "unknown"
    };

    public static string? NormalizeValue(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) ||
            value.Trim().Length > HardwareComponentDto.MaximumValueLength) return null;
        var compact = Compact(value);
        if (compact.Length < 2 || UnavailableValues.Contains(compact) ||
            compact.All(character => character == '0') ||
            compact.Length >= 4 && compact.All(character => character == 'F') ||
            compact.Length >= 4 && compact.Distinct().Count() == 1) return null;
        return compact;
    }

    public static IReadOnlyList<HardwareComponentDto> Normalize(IEnumerable<HardwareComponentDto>? components) =>
        (HardwareComponentDto[])[.. (components ?? []).Where(component => component is not null && IsSupported(component.Kind))
        .Select(component => new { component.Kind, Value = NormalizeValue(component.Value) })
        .Where(component => component.Value is not null).GroupBy(component => component.Kind)
        .Select(group => new HardwareComponentDto(group.Key, group.Select(component => component.Value!)
            .OrderBy(value => value, StringComparer.Ordinal).First()))
        .OrderBy(component => Array.IndexOf(OrderedKinds, component.Kind))];

    public static int Mask(IEnumerable<HardwareComponentKind> kinds) => kinds.Aggregate(0,
        (mask, kind) => IsSupported(kind) ? mask | 1 << Array.IndexOf(OrderedKinds, kind) : mask);

    public static int ComponentCount(int mask) => BitOperations.PopCount((uint)(mask & AllComponentsMask));

    public static int RequiredMatches(int count) => count <= 1 ? count : count - 1;

    public static bool CanMatchSubset(int ruleMask, int candidateMask, int matchingMask)
    {
        if (ruleMask <= 0 || candidateMask <= 0 || matchingMask <= 0
            || ((ruleMask | candidateMask | matchingMask) & ~AllComponentsMask) != 0) return false;
        return (matchingMask & ruleMask & candidateMask) == matchingMask
               && ComponentCount(matchingMask) >= RequiredMatches(ComponentCount(ruleMask | candidateMask));
    }

    /// <summary>Compares values by kind; changed, missing and added kinds each count as one difference.</summary>
    public static HardwareMatchResult Compare(IReadOnlyDictionary<HardwareComponentKind, string> candidate,
        IReadOnlyDictionary<HardwareComponentKind, string> rule)
    {
        var candidateMask =
            Mask(candidate.Where(pair => !string.IsNullOrWhiteSpace(pair.Value)).Select(pair => pair.Key));
        var ruleMask = Mask(rule.Where(pair => !string.IsNullOrWhiteSpace(pair.Value)).Select(pair => pair.Key));
        var matchingMask = Mask(OrderedKinds.Where(kind => candidate.TryGetValue(kind, out var value)
                                                           && !string.IsNullOrWhiteSpace(value) &&
                                                           rule.TryGetValue(kind, out var previous)
                                                           && string.Equals(value, previous,
                                                               StringComparison.Ordinal)));
        return new HardwareMatchResult(CanMatchSubset(ruleMask, candidateMask, matchingMask),
            ComponentCount(matchingMask),
            ComponentCount(ruleMask | candidateMask));
    }

    public static HardwareMatchResult CompareIndexed(IReadOnlyDictionary<string, string> candidate,
        IReadOnlyDictionary<string, string> rule) => Compare(Indexed(candidate), Indexed(rule));

    private static Dictionary<HardwareComponentKind, string> Indexed(IReadOnlyDictionary<string, string> values) =>
        values.Select(pair => new { Kind = ParseKind(pair.Key), pair.Value })
            .Where(pair => IsSupported(pair.Kind) && !string.IsNullOrWhiteSpace(pair.Value)).GroupBy(pair => pair.Kind)
            .ToDictionary(group => group.Key,
                group => group.Select(pair => pair.Value).OrderBy(value => value, StringComparer.Ordinal).First());

    private static string Compact(string? value) => new((value ?? string.Empty).Where(char.IsLetterOrDigit)
        .Select(char.ToUpperInvariant).ToArray());
}
