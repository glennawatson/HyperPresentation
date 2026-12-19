// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Sheets;

/// <summary>How a sheet view turns from one row to the next while one shows at a time. It turns at once while the app reduces motion.</summary>
/// <param name="Effect">The effect.</param>
/// <param name="Seconds">How long it takes.</param>
[DebuggerDisplay("SheetTurn: {Effect} over {Seconds}s")]
public readonly record struct SheetTurn(SheetTurnEffect Effect, double Seconds)
{
    /// <summary>Gets the way the effect moves, in degrees anticlockwise from left to right; it moves along the nearest of the four straight ways.</summary>
    public int Direction { get; init; }

    /// <summary>Gets a value indicating whether a split's line or the blinds' strips stand upright.</summary>
    public bool IsVertical { get; init; }

    /// <summary>Gets a value indicating whether a split or a box closes in from the edges and does not open from the middle.</summary>
    public bool IsInward { get; init; }

    /// <summary>Gets the size a covering sheet starts at, or an uncovering one ends at, beside its own; 1 keeps its size.</summary>
    public double Scale { get; init; } = 1;

    /// <summary>Gets a value indicating whether the turn takes any time.</summary>
    internal bool Plays => Effect != SheetTurnEffect.None && Seconds > 0;
}
