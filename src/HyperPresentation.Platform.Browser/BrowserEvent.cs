// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Platform.Browser;

/// <summary>One thing the page says happened, as the six numbers it was written in. What each value means depends on the kind.</summary>
/// <param name="Kind">What happened.</param>
/// <param name="First">The first value, such as an x or a width.</param>
/// <param name="Second">The second value, such as a y or a height.</param>
/// <param name="Third">The third value, such as a button or a scale.</param>
/// <param name="Fourth">The fourth value, which is the modifier keys where the kind has them.</param>
/// <param name="Fifth">The fifth value, which no kind uses yet.</param>
[DebuggerDisplay("BrowserEvent {Kind} ({First}, {Second}, {Third}, {Fourth})")]
public readonly record struct BrowserEvent(BrowserEventKind Kind, double First, double Second, double Third, double Fourth, double Fifth)
{
    /// <summary>The numbers of one record. It is internal because a constant others could read would be copied into their assemblies.</summary>
    internal const int Length = 6;

    /// <summary>The largest kind this version knows.</summary>
    private const int LastKind = (int)BrowserEventKind.TextCommitted;

    /// <summary>Reads one record.</summary>
    /// <param name="record">The record's numbers, at least <see cref="Length"/> of them.</param>
    /// <returns>The event, of kind <see cref="BrowserEventKind.None"/> when the page wrote a kind this version does not know.</returns>
    /// <exception cref="ArgumentException">The record is shorter than <see cref="Length"/>.</exception>
    public static BrowserEvent Read(ReadOnlySpan<double> record)
    {
        if (record.Length < Length)
        {
            throw new ArgumentException($"A record has {Length} numbers.", nameof(record));
        }

        // A number that is not a number, or is too large, becomes one that is out of range.
        var number = (int)record[0];
        var kind = number is >= 1 and <= LastKind ? (BrowserEventKind)number : BrowserEventKind.None;
        return new(kind, record[1], record[2], record[3], record[4], record[^1]);
    }
}
