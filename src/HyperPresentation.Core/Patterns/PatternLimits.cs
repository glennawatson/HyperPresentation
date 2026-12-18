// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Diagnostics;

namespace HyperPresentation.Core.Patterns;

/// <summary>The most a pattern may ask for while it is compiled and matched.</summary>
/// <param name="MaxPatternLength">The longest pattern.</param>
/// <param name="MaxProgram">The most instructions a pattern may compile to.</param>
/// <param name="MaxDepth">The most groups inside one another.</param>
/// <param name="MaxRepeat">The largest count a repetition may give.</param>
/// <param name="MaxSteps">The most steps one match may take.</param>
/// <param name="Timeout">The longest one match may take.</param>
[DebuggerDisplay("PatternLimits: {MaxSteps} steps in {Timeout}")]
public sealed record PatternLimits(int MaxPatternLength, int MaxProgram, int MaxDepth, int MaxRepeat, long MaxSteps, TimeSpan Timeout)
{
    /// <summary>The usual longest pattern.</summary>
    private const int UsualPatternLength = 512;

    /// <summary>The usual most instructions.</summary>
    private const int UsualProgram = 2000;

    /// <summary>The usual deepest groups.</summary>
    private const int UsualDepth = 32;

    /// <summary>The usual largest repetition.</summary>
    private const int UsualRepeat = 1000;

    /// <summary>The usual most steps.</summary>
    private const long UsualSteps = 4_000_000;

    /// <summary>The usual longest time in milliseconds.</summary>
    private const int UsualMilliseconds = 250;

    /// <summary>Gets the limits used when a caller sets none of its own.</summary>
    public static PatternLimits Default { get; } =
        new(UsualPatternLength, UsualProgram, UsualDepth, UsualRepeat, UsualSteps, TimeSpan.FromMilliseconds(UsualMilliseconds));
}
