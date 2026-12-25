// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Diagnostics;

namespace HyperPresentation.Platform.Browser;

/// <summary>
/// Makes an app's saved files last between visits to a page. A program in a page writes its files to memory, which a reload
/// empties. This copies the kept files into memory before the app starts, and afterwards copies each file that changed back to
/// the page's storage. The app's own code reads and writes files exactly as it does on a desktop.
/// </summary>
/// <param name="page">The page's storage.</param>
/// <param name="root">The folder in memory whose files are kept.</param>
[DebuggerDisplay("BrowserStorage: {_kept.Count} files kept under {_root}")]
public sealed class BrowserStorage(IPageStorage page, string root)
{
    /// <summary>The folder in memory whose files are kept, with no separator at its end.</summary>
    private readonly string _root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));

    /// <summary>Each kept file's name, with its size and the time it was written when it was last copied to the page.</summary>
    private readonly Dictionary<string, (long Length, DateTime Written)> _kept = [with(StringComparer.Ordinal)];

    /// <summary>The names seen in one pass over the folder, kept between passes so a pass allocates nothing for it.</summary>
    private readonly HashSet<string> _seen = [with(StringComparer.Ordinal)];

    /// <summary>The names found to be gone in one pass.</summary>
    private readonly List<string> _gone = [];

    /// <summary>Copies the kept files into memory, then has the page say when they may have changed.</summary>
    /// <param name="page">The page's storage, opened.</param>
    /// <param name="root">The folder in memory whose files are kept.</param>
    /// <returns>The storage, which the page keeps alive through what it calls.</returns>
    public static BrowserStorage Start(IPageStorage page, string root)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentException.ThrowIfNullOrEmpty(root);
        var storage = new BrowserStorage(page, root);
        storage.Restore();
        if (page.Keeps)
        {
            page.Watch(storage.SaveChanged);
        }

        return storage;
    }

    /// <summary>Finds the file in memory a kept name stands for.</summary>
    /// <param name="root">The folder in memory, with no separator at its end.</param>
    /// <param name="name">The kept name, with forward slashes.</param>
    /// <returns>The path, or <see langword="null"/> for a name that would leave the folder.</returns>
    public static string? PathOf(string root, string name)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(name);
        var path = Path.GetFullPath(Path.Combine(root, name.Replace('/', Path.DirectorySeparatorChar)));
        return path.Length > root.Length + 1 && path.StartsWith(root, StringComparison.Ordinal) && path[root.Length] == Path.DirectorySeparatorChar ? path : null;
    }

    /// <summary>Copies each file that changed since the last pass to the page, and stops keeping each that is gone.</summary>
    public void SaveChanged()
    {
        _seen.Clear();
        if (Directory.Exists(_root))
        {
            foreach (var file in Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories))
            {
                Save(file);
            }
        }

        _gone.Clear();
        foreach (var name in _kept.Keys)
        {
            if (!_seen.Contains(name))
            {
                _gone.Add(name);
            }
        }

        foreach (var name in _gone)
        {
            _ = _kept.Remove(name);
            page.Delete(name);
        }
    }

    /// <summary>Copies the kept files into memory.</summary>
    private void Restore()
    {
        var count = page.Count;
        for (var index = 0; index < count; index++)
        {
            var name = page.NameOf(index);
            if (PathOf(_root, name) is not { } path)
            {
                continue;
            }

            var size = page.SizeOf(index);
            var bytes = ArrayPool<byte>.Shared.Rent(size);
            try
            {
                page.Read(index, bytes.AsSpan(0, size));
                _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllBytes(path, bytes.AsSpan(0, size));
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(bytes);
            }

            _kept[name] = (size, File.GetLastWriteTimeUtc(path));
        }

        page.Release();
    }

    /// <summary>Copies one file to the page when it is new or changed.</summary>
    /// <param name="file">The file in memory.</param>
    private void Save(string file)
    {
        var name = Path.GetRelativePath(_root, file).Replace(Path.DirectorySeparatorChar, '/');
        using var handle = File.OpenHandle(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var mark = (RandomAccess.GetLength(handle), File.GetLastWriteTimeUtc(handle));
        _ = _seen.Add(name);
        if (_kept.TryGetValue(name, out var kept) && kept == mark)
        {
            return;
        }

        var size = (int)mark.Item1;
        var bytes = ArrayPool<byte>.Shared.Rent(size);
        try
        {
            var read = RandomAccess.Read(handle, bytes.AsSpan(0, size), 0);
            page.Write(name, bytes.AsSpan(0, read));
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(bytes);
        }

        _kept[name] = mark;
    }
}
