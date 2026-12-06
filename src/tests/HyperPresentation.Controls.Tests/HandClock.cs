// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Tests;

/// <summary>A clock the test moves by hand, one second counting as one tick frequency.</summary>
internal sealed class HandClock : TimeProvider
{
    /// <summary>The ticks passed.</summary>
    private long _ticks;

    /// <inheritdoc/>
    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    /// <inheritdoc/>
    public override long GetTimestamp() => _ticks;

    /// <summary>Moves the clock on.</summary>
    /// <param name="by">How far.</param>
    internal void Advance(TimeSpan by) => _ticks += by.Ticks;
}
