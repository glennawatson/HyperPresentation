// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Blocks;

/// <summary>A group a source finished loading, or failed to load, waiting for the UI thread to take it.</summary>
/// <param name="Group">The group's number.</param>
/// <param name="Generation">Which source the group was asked of, so one that arrives after the source changed is dropped.</param>
/// <param name="Blocks">The group's blocks; none when the load failed.</param>
/// <param name="Failure">Why the load failed, or <see langword="null"/> when it did not.</param>
[DebuggerDisplay("BlockArrival: group {Group}")]
public sealed record BlockArrival(int Group, int Generation, TextBlock[] Blocks, Exception? Failure)
{
    /// <summary>Gets what is cancelled when the load is given up, so what it brought is dropped.</summary>
    public CancellationToken Wanted { get; init; }
}
