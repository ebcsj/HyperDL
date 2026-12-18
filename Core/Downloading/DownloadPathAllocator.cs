using System.IO;

namespace HyperDL.Core;

/// <summary>
/// Serializes selection of destination paths for concurrent downloads. A path
/// stays reserved for the lifetime of its job so two downloads with the same
/// server-provided file name cannot open the same .part file.
/// </summary>
public sealed class DownloadPathAllocator
{
    private readonly object _sync = new();
    private readonly HashSet<string> _reserved = new(StringComparer.OrdinalIgnoreCase);

    public string Reserve(string directory, string fileName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);

        lock (_sync)
        {
            Directory.CreateDirectory(directory);
            var candidate = Path.Combine(directory, fileName);
            if (IsAvailable(candidate))
            {
                _reserved.Add(candidate);
                return candidate;
            }

            var name = Path.GetFileNameWithoutExtension(fileName);
            var extension = Path.GetExtension(fileName);
            for (var suffix = 1; ; suffix++)
            {
                candidate = Path.Combine(directory, $"{name} ({suffix}){extension}");
                if (IsAvailable(candidate))
                {
                    _reserved.Add(candidate);
                    return candidate;
                }
            }
        }
    }

    public void Release(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        lock (_sync)
        {
            _reserved.Remove(path);
        }
    }

    private bool IsAvailable(string path) =>
        !_reserved.Contains(path) &&
        !File.Exists(path) &&
        !File.Exists(path + ".part");
}
