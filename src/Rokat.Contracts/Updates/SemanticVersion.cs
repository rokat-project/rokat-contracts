using System.Diagnostics.CodeAnalysis;

namespace Rokat.Contracts.Updates;

/// <summary>Compares application versions using SemVer precedence, without parsing unbounded numbers into integers.</summary>
public sealed class SemanticVersion : IComparable<SemanticVersion>
{
    private readonly string[] _core;
    private readonly string[] _prerelease;

    private SemanticVersion(string[] core, string[] prerelease)
    {
        _core = core;
        _prerelease = prerelease;
    }

    public static bool TryParse(string? value, [NotNullWhen(true)] out SemanticVersion? version)
    {
        version = null;
        if (value is not { Length: > 0 and <= 256 }) return false;
        var build = value.Split('+', 2);
        if (build.Length == 2 && !ValidIdentifiers(build[1].Split('.'), numericLeadingZeros: true)) return false;
        var parts = build[0].Split('-', 2);
        var core = parts[0].Split('.');
        if (core.Length != 3 || !core.All(id => IsNumber(id) && !HasLeadingZero(id))) return false;
        var prerelease = parts.Length == 2 ? parts[1].Split('.') : [];
        if (!ValidIdentifiers(prerelease, numericLeadingZeros: false)) return false;
        version = new SemanticVersion(core, prerelease);
        return true;
    }

    public static bool IsBelow(string? installed, string? minimum) =>
        TryParse(installed, out var current) && TryParse(minimum, out var floor) && current.CompareTo(floor) < 0;

    public int CompareTo(SemanticVersion? other)
    {
        if (other is null) return 1;
        for (var i = 0; i < _core.Length; i++)
        {
            var order = CompareNumber(_core[i], other._core[i]);
            if (order != 0) return order;
        }

        if (_prerelease.Length == 0 || other._prerelease.Length == 0)
            return other._prerelease.Length.CompareTo(_prerelease.Length);

        for (var i = 0; i < Math.Min(_prerelease.Length, other._prerelease.Length); i++)
        {
            var left = _prerelease[i];
            var right = other._prerelease[i];
            if (left == right) continue;
            var numeric = IsNumber(left);
            if (numeric != IsNumber(right)) return numeric ? -1 : 1;
            return numeric ? CompareNumber(left, right) : string.CompareOrdinal(left, right);
        }

        return _prerelease.Length.CompareTo(other._prerelease.Length);
    }

    private static bool ValidIdentifiers(string[] values, bool numericLeadingZeros) => values.All(id =>
        id.Length > 0 && id.All(c => char.IsAsciiLetterOrDigit(c) || c == '-') &&
        (numericLeadingZeros || !HasLeadingZero(id) || !IsNumber(id)));

    private static bool HasLeadingZero(string value) => value.Length > 1 && value[0] == '0';
    private static bool IsNumber(string value) => value.Length > 0 && value.All(char.IsAsciiDigit);

    private static int CompareNumber(string left, string right) =>
        left.Length == right.Length ? string.CompareOrdinal(left, right) : left.Length.CompareTo(right.Length);
}
