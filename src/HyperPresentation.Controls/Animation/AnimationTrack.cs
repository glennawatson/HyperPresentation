// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Animation;

/// <summary>One property of one element, moved from a value to another over a time.</summary>
/// <param name="Element">The element.</param>
/// <param name="Property">The property.</param>
/// <param name="To">The value it ends at.</param>
[DebuggerDisplay("AnimationTrack: {Property.Name} to {To}")]
public sealed record AnimationTrack(IElement Element, AnimatedProperty Property, double To)
{
    /// <summary>The time a track takes when none is given, in milliseconds: long enough to follow, short enough not to wait for.</summary>
    private const int UsualMilliseconds = 150;

    /// <summary>Gets the value it starts from, or NaN to start from the value the element has when the storyboard starts.</summary>
    public double From { get; init; } = double.NaN;

    /// <summary>Gets how long it takes.</summary>
    public TimeSpan Duration { get; init; } = TimeSpan.FromMilliseconds(UsualMilliseconds);

    /// <summary>Gets how long it waits at its first value after the storyboard starts.</summary>
    public TimeSpan Delay { get; init; }

    /// <summary>Gets how it gathers and loses speed.</summary>
    public Easing Easing { get; init; }
}
