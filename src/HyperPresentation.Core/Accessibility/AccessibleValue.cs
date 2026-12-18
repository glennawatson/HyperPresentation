// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Core.Accessibility;

/// <summary>What an element is set to, such as a slider's level or a drop-down list's choice.</summary>
/// <param name="Text">The value as words, or empty when the number says it all.</param>
/// <param name="Current">The value as a number, or 0 for a value that is only words.</param>
/// <param name="Minimum">The lowest number the element takes.</param>
/// <param name="Maximum">The highest number the element takes. A value that is only words has a maximum equal to its minimum.</param>
/// <param name="Step">The amount one step changes the number by, or 0 when it has none.</param>
[DebuggerDisplay("AccessibleValue: {Current} {Text}")]
public sealed record AccessibleValue(string Text, double Current, double Minimum, double Maximum, double Step)
{
    /// <summary>Gets a value indicating whether the value is a number within a range.</summary>
    public bool IsRange => Maximum > Minimum;

    /// <summary>
    /// Gets a number set by an element whose value moves on its own, such as playing media: readers are told of a change only
    /// when the stamp changes. 0, the usual, tells every change.
    /// </summary>
    public long Stamp { get; init; }

    /// <summary>Makes a value that is only words.</summary>
    /// <param name="text">The words.</param>
    /// <returns>The value.</returns>
    public static AccessibleValue Words(string text) => new(text, 0, 0, 0, 0);
}
