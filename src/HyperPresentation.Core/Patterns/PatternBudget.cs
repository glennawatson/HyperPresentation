// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Threading;

namespace HyperPresentation.Core.Patterns;

/// <summary>What one match has left of its steps and time.</summary>
internal ref struct PatternBudget
{
    /// <summary>The steps between looks at the clock and the token.</summary>
    private const int Stride = 4096;

    /// <summary>The limits.</summary>
    private readonly PatternLimits _limits;

    /// <summary>Cancels the match.</summary>
    private readonly CancellationToken _token;

    /// <summary>When the clock was first looked at, or 0 before then.</summary>
    private long _started;

    /// <summary>The steps taken.</summary>
    private long _steps;

    /// <summary>The steps at which the clock is next looked at.</summary>
    private long _nextLook;

    /// <summary>Initializes a new instance of the <see cref="PatternBudget"/> struct.</summary>
    /// <param name="limits">The limits.</param>
    /// <param name="token">Cancels the match.</param>
    internal PatternBudget(PatternLimits limits, CancellationToken token)
    {
        _limits = limits;
        _token = token;

        // Most matches end within a few steps, so the clock is read only once one has run for a while.
        _nextLook = Stride;
        Reason = string.Empty;
    }

    /// <summary>Gets or sets the entries the match may still add to a table.</summary>
    internal int Extensions { get; set; }

    /// <summary>Gets why the match stopped, or empty while it may go on.</summary>
    internal string Reason { get; private set; }

    /// <summary>Counts steps.</summary>
    /// <param name="steps">The number taken.</param>
    /// <returns><see langword="true"/> while the match may go on.</returns>
    internal bool Spend(int steps)
    {
        _steps += steps;
        if (_steps > _limits.MaxSteps)
        {
            Reason = $"matching takes more than {_limits.MaxSteps} steps";
            return false;
        }

        if (_steps < _nextLook)
        {
            return true;
        }

        _nextLook = _steps + Stride;
        _token.ThrowIfCancellationRequested();
        var now = Stopwatch.GetTimestamp();
        _started = _started == 0 ? now : _started;
        var elapsed = (double)(now - _started) / Stopwatch.Frequency;
        if (elapsed < _limits.Timeout.TotalSeconds)
        {
            return true;
        }

        Reason = $"matching takes longer than {(int)_limits.Timeout.TotalMilliseconds} milliseconds";
        return false;
    }

    /// <summary>Takes one entry from what the match may add to a table.</summary>
    /// <returns><see langword="true"/> while there was one.</returns>
    internal bool MayExtend()
    {
        Extensions--;
        return Extensions >= 0;
    }
}
