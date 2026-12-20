// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.PropertyEditing;

/// <summary>Reads how a number is written.</summary>
public static class NumberDecimals
{
    /// <summary>Gets the decimal places a number is written with, so its editor shows it as given.</summary>
    /// <param name="value">The number as text in the invariant culture.</param>
    /// <returns>The places, at most as many as a <see cref="NumberBox"/> shows.</returns>
    public static int DecimalsOf(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var point = value.IndexOf('.', StringComparison.Ordinal);
        return point < 0 ? 0 : Math.Min(value.Length - point - 1, NumberBox.MostDecimals);
    }
}
