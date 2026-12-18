// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Blocks;

namespace HyperPresentation.Controls.Tests;

/// <summary>A block source that runs out of memory when asked for a group, which nothing should hide.</summary>
internal sealed class FatalBlockSource : IBlockSource
{
    /// <inheritdoc/>
    public int Count => 1;

    /// <inheritdoc/>
    public int GroupSize => 1;

    /// <inheritdoc/>
    public ValueTask<IReadOnlyList<TextBlock>> LoadAsync(int group, CancellationToken cancellationToken) => throw new MemoryShortageException();
}
