using System.Security.Cryptography;

namespace Rokat.Contracts.Transport;

/// <summary>Creates the private service identity once and rejects incomplete, replaced or corrupted key material.</summary>
public static class TransportKeyFile
{
    public const string Name = "transport-identity.v1";
    private static ReadOnlySpan<byte> Magic => "RKI1"u8;
    private const int Prefix = 4 + 16 + 32;

    /// <summary>Creates only on a new installation. Existing instances must always use Load.</summary>
    public static TransportKeys Create(string directory, Guid instanceId)
    {
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, Name);
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        var keys = TransportKeys.Create(instanceId);
        var identity = keys.ExportIdentityPrivateKey();
        var noise = keys.ExportNoisePrivateKey();
        var data = new byte[Prefix + identity.Length + SHA256.HashSizeInBytes];
        try
        {
            Magic.CopyTo(data);
            instanceId.TryWriteBytes(data.AsSpan(4, 16), bigEndian: true, out _);
            noise.CopyTo(data, 20);
            identity.CopyTo(data, Prefix);
            SHA256.HashData(data.AsSpan(0, data.Length - SHA256.HashSizeInBytes),
                data.AsSpan(data.Length - SHA256.HashSizeInBytes));
            var options = new FileStreamOptions { Access = FileAccess.Write, Mode = FileMode.CreateNew,
                Share = FileShare.None, Options = FileOptions.WriteThrough };
            if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
            using (var stream = new FileStream(temporary, options))
            {
                stream.Write(data);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temporary, path, overwrite: false);
            return keys;
        }
        catch
        {
            keys.Dispose();
            throw;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(data);
            CryptographicOperations.ZeroMemory(identity);
            CryptographicOperations.ZeroMemory(noise);
            File.Delete(temporary);
        }
    }

    public static TransportKeys Load(string directory)
    {
        var path = Path.Combine(directory, Name);
        if (!File.Exists(path))
            throw new InvalidDataException("Transport identity is missing. Restore the matching private backup.");
        if (!OperatingSystem.IsWindows() &&
            (File.GetUnixFileMode(path) & ~(UnixFileMode.UserRead | UnixFileMode.UserWrite)) != 0)
            throw new InvalidDataException("The transport identity must have private file permissions.");
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (stream.Length is < Prefix + 33 or > 1024) throw Invalid();
        var data = new byte[stream.Length];
        try
        {
            stream.ReadExactly(data);
            if (!data.AsSpan(0, 4).SequenceEqual(Magic) ||
                !CryptographicOperations.FixedTimeEquals(
                    SHA256.HashData(data.AsSpan(0, data.Length - SHA256.HashSizeInBytes)),
                    data.AsSpan(data.Length - SHA256.HashSizeInBytes))) throw Invalid();
            return TransportKeys.Import(new Guid(data.AsSpan(4, 16), bigEndian: true),
                data.AsSpan(Prefix, data.Length - Prefix - SHA256.HashSizeInBytes), data.AsSpan(20, 32));
        }
        catch (CryptographicException) { throw Invalid(); }
        finally { CryptographicOperations.ZeroMemory(data); }
    }

    private static InvalidDataException Invalid() =>
        new("Transport identity is invalid. Restore the matching private backup.");
}
