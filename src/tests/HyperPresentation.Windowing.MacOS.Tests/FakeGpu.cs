// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// A stand-in GPU for the frame ring: command buffers finish when a test says so, waiting finishes the one waited for, and every
/// hold taken and given back is counted so a test can see a hold given back twice or a buffer released before it finished.
/// </summary>
internal sealed class FakeGpu
{
    /// <summary>The handles that finished.</summary>
    private readonly HashSet<nint> _finished = [];

    /// <summary>The holds taken on each handle that were not yet given back.</summary>
    private readonly Dictionary<nint, int> _holds = [];

    /// <summary>The handles that failed because the GPU is gone.</summary>
    private readonly HashSet<nint> _lost = [];

    /// <summary>Gets the number of waits made on a buffer that had not finished.</summary>
    internal int Waits { get; private set; }

    /// <summary>Gets the number of holds taken in all.</summary>
    internal int Retains { get; private set; }

    /// <summary>Gets the number of holds given back in all.</summary>
    internal int Releases { get; private set; }

    /// <summary>Gets the number of holds given back for a buffer that had not finished, or that was held no more.</summary>
    internal int Violations { get; private set; }

    /// <summary>Gets the number of holds still out.</summary>
    internal int HoldsOut => _holds.Values.Sum();

    /// <summary>Makes a command buffer one that fails because the GPU is gone.</summary>
    /// <param name="commands">The handle.</param>
    internal void Lose(nint commands) => _ = _lost.Add(commands);

    /// <summary>Gets whether a command buffer failed because the GPU is gone.</summary>
    /// <param name="commands">The handle.</param>
    /// <returns><see langword="true"/> when it did.</returns>
    internal bool FoundDeviceLost(nint commands) => _lost.Contains(commands);

    /// <summary>Marks a command buffer as finished.</summary>
    /// <param name="commands">The handle.</param>
    internal void Finish(nint commands) => _ = _finished.Add(commands);

    /// <summary>Tells whether a command buffer finished.</summary>
    /// <param name="commands">The handle.</param>
    /// <returns><see langword="true"/> when it did.</returns>
    internal bool IsFinished(nint commands) => _finished.Contains(commands);

    /// <summary>Waits for a command buffer, which finishes it.</summary>
    /// <param name="commands">The handle.</param>
    internal void Wait(nint commands)
    {
        Waits++;
        _ = _finished.Add(commands);
    }

    /// <summary>Takes a hold on a command buffer.</summary>
    /// <param name="commands">The handle.</param>
    internal void Retain(nint commands)
    {
        Retains++;
        _holds[commands] = _holds.GetValueOrDefault(commands) + 1;
    }

    /// <summary>Gives back a hold, noting a violation when the buffer was not finished or was not held.</summary>
    /// <param name="commands">The handle.</param>
    internal void Release(nint commands)
    {
        Releases++;
        var held = _holds.GetValueOrDefault(commands);
        if (held == 0 || !_finished.Contains(commands))
        {
            Violations++;
        }

        _holds[commands] = Math.Max(held - 1, 0);
    }
}
