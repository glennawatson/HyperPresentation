// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Blocks;

/// <summary>A block source over blocks already in memory, handed over in groups without waiting.</summary>
[DebuggerDisplay("ListBlockSource: {Count} blocks")]
public sealed class ListBlockSource : IBlockSource
{
    /// <summary>The blocks handed over by default in each group.</summary>
    private const int GroupSizeDefault = 64;

    /// <summary>The blocks.</summary>
    private readonly IReadOnlyList<TextBlock> _blocks;

    /// <summary>Initializes a new instance of the <see cref="ListBlockSource"/> class.</summary>
    /// <param name="blocks">The blocks, which are read as groups are asked for.</param>
    public ListBlockSource(IReadOnlyList<TextBlock> blocks)
        : this(blocks, GroupSizeDefault)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ListBlockSource"/> class.</summary>
    /// <param name="blocks">The blocks, which are read as groups are asked for.</param>
    /// <param name="groupSize">How many blocks a group holds; less than one is taken as one.</param>
    public ListBlockSource(IReadOnlyList<TextBlock> blocks, int groupSize)
    {
        ArgumentNullException.ThrowIfNull(blocks);
        _blocks = blocks;
        GroupSize = Math.Max(1, groupSize);
    }

    /// <summary>Gets how many blocks a group holds when the source is made without saying.</summary>
    public static int DefaultGroupSize => GroupSizeDefault;

    /// <inheritdoc/>
    public int Count => _blocks.Count;

    /// <inheritdoc/>
    public int GroupSize { get; }

    /// <inheritdoc/>
    public ValueTask<IReadOnlyList<TextBlock>> LoadAsync(int group, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // A group before the first or past the last has no blocks; the first is a long, because a far group's start passes an int.
        var first = (long)group * GroupSize;
        var count = group < 0 ? 0 : (int)Math.Clamp(_blocks.Count - first, 0, GroupSize);
        var blocks = new TextBlock[count];
        for (var i = 0; i < count; i++)
        {
            blocks[i] = _blocks[(int)first + i];
        }

        return ValueTask.FromResult<IReadOnlyList<TextBlock>>(blocks);
    }
}
