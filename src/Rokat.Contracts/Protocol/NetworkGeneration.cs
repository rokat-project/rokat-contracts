using System.Buffers.Binary;

namespace Rokat.Contracts.Protocol;

/// <summary>Orders recovery key rotations without consulting a clock or retaining every old key on the server.</summary>
public static class NetworkGeneration
{
    /// <summary>Reads the unsigned epoch from the first group of the canonical UUID. Zero denotes no copy.</summary>
    public static uint Epoch(Guid value)
    {
        Span<byte> bytes = stackalloc byte[16];
        value.TryWriteBytes(bytes);
        return BinaryPrimitives.ReadUInt32LittleEndian(bytes);
    }

    /// <summary>Creates a fresh branch one epoch beyond every observed generation.</summary>
    public static Guid Next(uint highestEpoch)
    {
        Span<byte> bytes = stackalloc byte[16];
        Guid.NewGuid().TryWriteBytes(bytes);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, checked(highestEpoch + 1));
        return new Guid(bytes);
    }
}
