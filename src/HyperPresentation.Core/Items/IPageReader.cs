// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Core.Items;

/// <summary>Reads the items of a <see cref="LazyItems{T}"/> from where they come from.</summary>
/// <typeparam name="T">The item type.</typeparam>
internal interface IPageReader<T> : IAsyncDisposable
{
    /// <summary>Gets a value indicating whether a read that failed can be tried again.</summary>
    bool CanRetry { get; }

    /// <summary>Reads the items that follow those already read.</summary>
    /// <param name="skip">How many were read.</param>
    /// <param name="take">The most to read.</param>
    /// <param name="cancellationToken">Ends the read.</param>
    /// <returns>The items there are so far, and whether they are the last.</returns>
    ValueTask<PageRead<T>> Read(int skip, int take, CancellationToken cancellationToken);
}
