// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Browser.Tests;

/// <summary>A page's storage with no page: the kept files are a dictionary, and each call is noted.</summary>
public sealed class FakePageStorage : IPageStorage
{
    /// <summary>The kept files a storage reads as it opens, in the order they were added.</summary>
    private readonly List<(string Name, byte[] Bytes)> _opened = [];

    /// <inheritdoc/>
    public bool Keeps { get; set; } = true;

    /// <inheritdoc/>
    public int Count => _opened.Count;

    /// <summary>Gets the files the page keeps now, by name.</summary>
    public Dictionary<string, byte[]> Kept { get; } = [with(StringComparer.Ordinal)];

    /// <summary>Gets the calls that changed what is kept, each as its name and the file's name.</summary>
    public List<string> Calls { get; } = [];

    /// <summary>Gets what the page calls when files may have changed, or <see langword="null"/> when it was never told what to call.</summary>
    public Action? Changed { get; private set; }

    /// <summary>Gets a value indicating whether the files read at opening were let go of.</summary>
    public bool IsReleased { get; private set; }

    /// <summary>Adds a file the storage reads as it opens.</summary>
    /// <param name="name">The file's name.</param>
    /// <param name="bytes">What is in the file.</param>
    public void Open(string name, byte[] bytes)
    {
        _opened.Add((name, bytes));
        Kept[name] = bytes;
    }

    /// <inheritdoc/>
    public string NameOf(int index) => _opened[index].Name;

    /// <inheritdoc/>
    public int SizeOf(int index) => _opened[index].Bytes.Length;

    /// <inheritdoc/>
    public void Read(int index, Span<byte> destination) => _opened[index].Bytes.CopyTo(destination);

    /// <inheritdoc/>
    public void Release() => IsReleased = true;

    /// <inheritdoc/>
    public void Write(string name, ReadOnlySpan<byte> bytes)
    {
        Kept[name] = bytes.ToArray();
        Calls.Add($"write {name}");
    }

    /// <inheritdoc/>
    public void Delete(string name)
    {
        _ = Kept.Remove(name);
        Calls.Add($"delete {name}");
    }

    /// <inheritdoc/>
    public void Watch(Action changed) => Changed = changed;

    /// <inheritdoc/>
    public Task<int> SettleAsync() => Task.FromResult(0);
}
