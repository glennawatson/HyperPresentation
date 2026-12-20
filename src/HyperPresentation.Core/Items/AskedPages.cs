// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Core.Items;

/// <summary>Reads pages by asking a method for each.</summary>
/// <typeparam name="T">The item type.</typeparam>
/// <param name="read">Reads a page from how many items to skip and how many to take.</param>
[DebuggerDisplay("AskedPages")]
internal sealed class AskedPages<T>(Func<int, int, CancellationToken, ValueTask<IReadOnlyList<T>>> read) : IPageReader<T>
{
    /// <inheritdoc/>
    public bool CanRetry => true;

    /// <inheritdoc/>
    public async ValueTask<PageRead<T>> Read(int skip, int take, CancellationToken cancellationToken)
    {
        var items = await read(skip, take, cancellationToken);
        return new(items, items.Count == 0);
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
