// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;

namespace HyperPresentation.Platform.Browser;

/// <summary>The page's own storage: its origin's private file system, reached through the page module.</summary>
/// <param name="storage">The storage's state in the page.</param>
/// <remarks>Excluded from coverage: every member is one call into the page, which the page tests run in a browser.</remarks>
[ExcludeFromCodeCoverage]
[DebuggerDisplay("PageStorage: {Count} files read")]
public sealed class PageStorage(JSObject storage) : IPageStorage
{
    /// <inheritdoc/>
    public bool Keeps
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => NativeMethods.StorageKeeps(storage);
    }

    /// <inheritdoc/>
    public int Count
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => NativeMethods.StorageCount(storage);
    }

    /// <summary>Opens the storage and reads every kept file.</summary>
    /// <param name="cancellationToken">Ends the wait.</param>
    /// <returns>A task that gives the storage.</returns>
    public static async Task<IPageStorage> OpenAsync(CancellationToken cancellationToken) =>
        new PageStorage(await NativeMethods.StorageOpenAsync().WaitAsync(cancellationToken).ConfigureAwait(false));

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string NameOf(int index) => NativeMethods.StorageName(storage, index);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int SizeOf(int index) => NativeMethods.StorageSize(storage, index);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Read(int index, Span<byte> destination) => NativeMethods.StorageRead(storage, index, destination);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Release() => NativeMethods.StorageRelease(storage);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Write(string name, ReadOnlySpan<byte> bytes) =>
        NativeMethods.StorageWrite(storage, name, MemoryMarshal.CreateSpan(ref MemoryMarshal.GetReference(bytes), bytes.Length));

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Delete(string name) => NativeMethods.StorageDelete(storage, name);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Watch(Action changed) => NativeMethods.StorageWatch(storage, changed);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task<int> SettleAsync() => NativeMethods.StorageSettledAsync(storage);

    /// <summary>Has the page say now that the program's files may have changed, as it does when the page is hidden.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Ask() => NativeMethods.StorageAsk(storage);
}
