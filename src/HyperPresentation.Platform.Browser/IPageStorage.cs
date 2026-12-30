// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Browser;

/// <summary>
/// The files a page keeps between visits, in its origin's private file system. A program's own files live in memory, which a
/// reload empties, so <see cref="BrowserStorage"/> copies them here and back. A test gives a fake in place of the page.
/// </summary>
public interface IPageStorage
{
    /// <summary>Gets a value indicating whether the browser gave the page a file system, which some do not in a private window.</summary>
    bool Keeps { get; }

    /// <summary>Gets the number of kept files, read when the storage was opened.</summary>
    int Count { get; }

    /// <summary>Gets the name of a kept file: its path under the storage's root, with forward slashes.</summary>
    /// <param name="index">The file's place.</param>
    /// <returns>The name.</returns>
    string NameOf(int index);

    /// <summary>Gets the size of a kept file.</summary>
    /// <param name="index">The file's place.</param>
    /// <returns>The size in bytes.</returns>
    int SizeOf(int index);

    /// <summary>Copies what is in a kept file.</summary>
    /// <param name="index">The file's place.</param>
    /// <param name="destination">Receives the bytes, and is the file's size.</param>
    void Read(int index, Span<byte> destination);

    /// <summary>Lets go of the kept files that were read as the storage opened.</summary>
    void Release();

    /// <summary>Keeps a file. The page copies the bytes, and writes them without holding the program.</summary>
    /// <param name="name">The file's name.</param>
    /// <param name="bytes">What is in the file.</param>
    void Write(string name, ReadOnlySpan<byte> bytes);

    /// <summary>Stops keeping a file.</summary>
    /// <param name="name">The file's name.</param>
    void Delete(string name);

    /// <summary>Has the page say when the program's files may have changed: after a person's press or key, and as the page is hidden or left.</summary>
    /// <param name="changed">What the page calls.</param>
    void Watch(Action changed);

    /// <summary>Waits for every write and delete asked for so far.</summary>
    /// <returns>A task that gives the number that failed.</returns>
    Task<int> SettleAsync();
}
