// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Globalization;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Writes the values of an element's properties as one line, so a test names what every one of them should be.</summary>
internal static class SetValues
{
    /// <summary>The line every element's shared properties make when a layout sets each of them.</summary>
    internal const string Shared = "11 12 2 Right False False tip 1";

    /// <summary>Writes values as one line, separated by spaces, lists in brackets.</summary>
    /// <param name="values">The values.</param>
    /// <returns>The line.</returns>
    internal static string Line(params object?[] values) => string.Join(' ', Array.ConvertAll(values, Text));

    /// <summary>Writes the properties every element shares, with the number of items in its context menu.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The line.</returns>
    internal static string SharedOf(IElement element) => Line(
        element.Width,
        element.Height,
        element.Grow,
        element.Dock,
        element.IsEnabled,
        element.IsVisible,
        element.ToolTip,
        element.ContextMenu?.Children.Count);

    /// <summary>Writes one value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The text; a dash for nothing.</returns>
    private static string Text(object? value)
    {
        if (value is null)
        {
            return "-";
        }

        if (value is not IEnumerable list || value is string)
        {
            return Convert.ToString(value, CultureInfo.InvariantCulture)!;
        }

        var items = new List<string>();
        foreach (var item in list)
        {
            items.Add(Text(item));
        }

        return $"[{string.Join(',', items)}]";
    }
}
