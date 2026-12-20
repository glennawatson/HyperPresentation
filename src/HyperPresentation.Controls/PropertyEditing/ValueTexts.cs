// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;

namespace HyperPresentation.Controls.PropertyEditing;

/// <summary>Writes values as the user's culture does.</summary>
public static class ValueTexts
{
    /// <summary>Writes a value.</summary>
    /// <typeparam name="TValue">The value's type.</typeparam>
    /// <param name="value">The value.</param>
    /// <returns>The text, or empty for <see langword="null"/>.</returns>
    public static string Of<TValue>(TValue value) =>
        (value is IFormattable formattable ? formattable.ToString(null, CultureInfo.CurrentCulture) : value?.ToString()) ?? string.Empty;
}
