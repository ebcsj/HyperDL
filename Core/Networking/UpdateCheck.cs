using System.Globalization;

namespace HyperDL.Core;

/// <summary>
/// Pure version-comparison logic for the update check. Accepts release tags
/// such as v1.3.0 and v1.3.0-beta.1, and tolerates the build metadata that the
/// .NET SDK appends to AssemblyInformationalVersion (for example 1.4.0+commit).
/// </summary>
public static class UpdateCheck
{
    public static bool IsNewerVersion(string? currentVersion, string? latestTag)
    {
        var current = Parse(currentVersion);
        var latest = Parse(latestTag);
        if (current is null || latest is null)
        {
            return false;
        }

        var numeric = CompareNumeric(current.Value.Numeric, latest.Value.Numeric);
        if (numeric != 0)
        {
            return numeric < 0;
        }

        // Same numeric version: a stable release is newer than a prerelease.
        if (current.Value.PreRelease.Length == 0 && latest.Value.PreRelease.Length == 0)
        {
            return false;
        }

        if (current.Value.PreRelease.Length == 0)
        {
            return false;
        }

        if (latest.Value.PreRelease.Length == 0)
        {
            return true;
        }

        return ComparePreRelease(current.Value.PreRelease, latest.Value.PreRelease) < 0;
    }

    private static int CompareNumeric(int[] left, int[] right)
    {
        for (var index = 0; index < Math.Max(left.Length, right.Length); index++)
        {
            var l = index < left.Length ? left[index] : 0;
            var r = index < right.Length ? right[index] : 0;
            if (l != r)
            {
                return l.CompareTo(r);
            }
        }

        return 0;
    }

    private static int ComparePreRelease(string[] left, string[] right)
    {
        var length = Math.Max(left.Length, right.Length);
        for (var index = 0; index < length; index++)
        {
            if (index >= left.Length)
            {
                return -1;
            }

            if (index >= right.Length)
            {
                return 1;
            }

            var leftPart = left[index];
            var rightPart = right[index];
            var leftIsNumeric = IsNumeric(leftPart);
            var rightIsNumeric = IsNumeric(rightPart);

            if (leftIsNumeric && rightIsNumeric)
            {
                // SemVer numeric identifiers can be arbitrarily large. Compare
                // them as digit strings to avoid OverflowException on tags from
                // the network (e.g. v1.4.1-beta.999999999999999999999999).
                var comparison = CompareNumericIdentifiers(leftPart, rightPart);
                if (comparison != 0)
                {
                    return comparison;
                }

                continue;
            }

            if (leftIsNumeric != rightIsNumeric)
            {
                // Numeric identifiers have lower precedence than alphanumeric.
                return leftIsNumeric ? -1 : 1;
            }

            var textComparison = string.CompareOrdinal(leftPart, rightPart);
            if (textComparison != 0)
            {
                return textComparison;
            }
        }

        return 0;
    }

    private static int CompareNumericIdentifiers(string left, string right)
    {
        var leftDigits = left.TrimStart('0');
        var rightDigits = right.TrimStart('0');
        if (leftDigits.Length != rightDigits.Length)
        {
            return leftDigits.Length.CompareTo(rightDigits.Length);
        }

        return string.CompareOrdinal(leftDigits, rightDigits);
    }

    private static bool IsNumeric(string value) =>
        value.Length > 0 && value.All(character => character is >= '0' and <= '9');

    private static (int[] Numeric, string[] PreRelease)? Parse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim().TrimStart('v', 'V');

        // The .NET SDK appends "+<commit>" to AssemblyInformationalVersion.
        // Build metadata does not affect semantic-version precedence.
        var metadataIndex = trimmed.IndexOf('+');
        if (metadataIndex >= 0)
        {
            trimmed = trimmed[..metadataIndex];
        }

        var dash = trimmed.IndexOf('-');
        if (dash == trimmed.Length - 1)
        {
            return null;
        }

        var numericText = dash >= 0 ? trimmed[..dash] : trimmed;
        var preReleaseText = dash >= 0 ? trimmed[(dash + 1)..] : string.Empty;

        var parts = numericText.Split('.');
        if (parts.Length is < 1 or > 4)
        {
            return null;
        }

        var numbers = new int[parts.Length];
        for (var index = 0; index < parts.Length; index++)
        {
            if (!int.TryParse(
                    parts[index],
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out var number))
            {
                return null;
            }

            numbers[index] = number;
        }

        if (preReleaseText.Length > 0)
        {
            var identifiers = preReleaseText.Split('.');
            if (identifiers.Any(identifier =>
                    identifier.Length == 0 ||
                    identifier.Any(character =>
                        !(character is >= '0' and <= '9' or >= 'A' and <= 'Z' or >= 'a' and <= 'z' or '-'))))
            {
                return null;
            }

            return (numbers, identifiers);
        }

        return (numbers, Array.Empty<string>());
    }
}
