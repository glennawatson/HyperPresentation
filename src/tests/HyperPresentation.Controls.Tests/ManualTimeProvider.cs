// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Tests;

/// <summary>A source of time the test moves by hand. Derives from <see cref="TimeProvider"/>, which .NET asks of a replacement clock.</summary>
[DebuggerDisplay("ManualTimeProvider: {_ticks} ticks")]
internal sealed class ManualTimeProvider : TimeProvider
{
    /// <summary>The ticks that have passed.</summary>
    private long _ticks;

    /// <inheritdoc/>
    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    /// <inheritdoc/>
    public override long GetTimestamp() => Interlocked.Read(ref _ticks);

    /// <summary>Moves time on.</summary>
    /// <param name="by">How far.</param>
    internal void Advance(TimeSpan by) => Interlocked.Add(ref _ticks, by.Ticks);
}
