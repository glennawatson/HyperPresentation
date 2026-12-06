// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Text.Shaping;

/// <summary>An OpenType layout feature to turn on or off when text is shaped (OpenType, "Feature tags").</summary>
/// <param name="Tag">The four-letter feature tag, such as <c>liga</c>, <c>smcp</c> or <c>kern</c>.</param>
/// <param name="Value">Zero turns the feature off; one turns it on. For a feature that offers alternates, such as <c>salt</c>, a larger value picks that alternate.</param>
[DebuggerDisplay("FontFeature: {Tag}={Value}")]
internal readonly record struct FontFeature(string Tag, int Value)
{
    /// <summary>Makes a request to turn a feature on.</summary>
    /// <param name="tag">The feature tag.</param>
    /// <returns>The request.</returns>
    internal static FontFeature On(string tag) => new(tag, 1);

    /// <summary>Makes a request to turn a feature off.</summary>
    /// <param name="tag">The feature tag.</param>
    /// <returns>The request.</returns>
    internal static FontFeature Off(string tag) => new(tag, 0);
}
