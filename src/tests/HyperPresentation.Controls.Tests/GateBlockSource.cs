// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Blocks;

namespace HyperPresentation.Controls.Tests;

/// <summary>A block source whose groups wait at a gate until a test opens it, so loads can be seen to start, finish, fail and be cancelled.</summary>
/// <param name="blocks">All the blocks.</param>
/// <param name="groupSize">How many blocks a group holds.</param>
internal sealed class GateBlockSource(TextBlock[] blocks, int groupSize) : IBlockSource
{
    /// <summary>Protects the lists, which loads and a test both use.</summary>
    private readonly Lock _gate = new();

    /// <summary>The gates of the groups asked for.</summary>
    private readonly Dictionary<int, TaskCompletionSource<IReadOnlyList<TextBlock>>> _gates = [];

    /// <summary>The groups asked for, in order.</summary>
    private readonly List<int> _requested = [];

    /// <summary>The groups whose request was cancelled.</summary>
    private readonly List<int> _cancelled = [];

    /// <inheritdoc/>
    public int Count => blocks.Length;

    /// <inheritdoc/>
    public int GroupSize => groupSize;

    /// <summary>Gets a value indicating whether a cancelled request ends at once; when not, the group still arrives once its gate is opened.</summary>
    internal bool Obeys { get; init; } = true;

    /// <summary>Gets the groups asked for, in order.</summary>
    internal int[] Requested
    {
        get
        {
            lock (_gate)
            {
                return [.. _requested];
            }
        }
    }

    /// <summary>Gets the groups whose request was cancelled.</summary>
    internal int[] Cancelled
    {
        get
        {
            lock (_gate)
            {
                return [.. _cancelled];
            }
        }
    }

    /// <inheritdoc/>
    public async ValueTask<IReadOnlyList<TextBlock>> LoadAsync(int group, CancellationToken cancellationToken)
    {
        var source = new TaskCompletionSource<IReadOnlyList<TextBlock>>(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_gate)
        {
            _requested.Add(group);
            _gates[group] = source;
        }

        try
        {
            return await source.Task.WaitAsync(Obeys ? cancellationToken : CancellationToken.None).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            lock (_gate)
            {
                _cancelled.Add(group);
            }

            throw;
        }
    }

    /// <summary>Opens a group's gate with its blocks.</summary>
    /// <param name="group">The group.</param>
    /// <returns>Whether the group had been asked for.</returns>
    internal bool Open(int group)
    {
        TaskCompletionSource<IReadOnlyList<TextBlock>>? source;
        lock (_gate)
        {
            _ = _gates.TryGetValue(group, out source);
        }

        return source is not null && source.TrySetResult(blocks.Skip(group * groupSize).Take(groupSize).ToArray());
    }

    /// <summary>Opens a group's gate with a failure.</summary>
    /// <param name="group">The group.</param>
    /// <returns>Whether the group had been asked for.</returns>
    internal bool Fail(int group)
    {
        TaskCompletionSource<IReadOnlyList<TextBlock>>? source;
        lock (_gate)
        {
            _ = _gates.TryGetValue(group, out source);
        }

        return source is not null && source.TrySetException(new InvalidOperationException("The group could not be read."));
    }
}
