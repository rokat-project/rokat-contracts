namespace Rokat.Contracts.Security;

/// <summary>Platforms that may provide a hardware fingerprint to the server.</summary>
public enum HardwarePlatform
{
    Unknown = 0,
    Windows = 1,
    Linux = 2,
    Web = 3
}

/// <summary>The six hardware components shared by local unlock, device history and server bans.</summary>
public enum HardwareComponentKind
{
    Unknown = 0,
    BiosUuid = 1,
    BaseboardSerial = 2,
    TpmId = 4,
    CpuId = 6,
    PhysicalDiskSerial = 8,
    MemorySerial = 10
}

/// <summary>A single non-secret hardware component supplied by a client.</summary>
public sealed record HardwareComponentDto(HardwareComponentKind Kind, string Value)
{
    public const int MaximumValueLength = 256;

    /// <summary>Validates the bounded wire representation before canonicalization.</summary>
    public void Validate()
    {
        if (!HardwareFingerprintPolicy.IsSupported(Kind))
            throw new ArgumentException("The hardware component kind is invalid.", nameof(Kind));

        if (string.IsNullOrWhiteSpace(Value) || Value.Length > MaximumValueLength)
            throw new ArgumentException("The hardware component value is invalid.", nameof(Value));

        if (HardwareFingerprintPolicy.NormalizeValue(Value) is null)
            throw new ArgumentException("The hardware component value is unavailable.", nameof(Value));
    }
}

/// <summary>A bounded collection of hardware components captured for one connection.</summary>
public sealed record HardwareFingerprintDto(HardwarePlatform Platform, IReadOnlyList<HardwareComponentDto> Components)
{
    public const int MaximumComponents = 6;

    /// <summary>Validates platform, component count, duplicate kinds, and component values.</summary>
    public void Validate()
    {
        if (!Enum.IsDefined(Platform) || Platform == HardwarePlatform.Unknown)
            throw new ArgumentException("The hardware platform is invalid.", nameof(Platform));
        if (Components is null || Components.Count > MaximumComponents)
            throw new ArgumentException($"A hardware fingerprint must contain at most {MaximumComponents} components.",
                nameof(Components));

        var kinds = new HashSet<HardwareComponentKind>();
        foreach (var component in Components)
        {
            if (component is null)
                throw new ArgumentException("A hardware component is required.", nameof(Components));
            component.Validate();
            if (!kinds.Add(component.Kind))
                throw new ArgumentException("A hardware fingerprint cannot contain duplicate component kinds.",
                    nameof(Components));
        }
    }
}
