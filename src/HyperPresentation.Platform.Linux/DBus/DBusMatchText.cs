// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;

namespace HyperPresentation.Platform.Linux.DBus;

/// <summary>Writes match rules and fits messages to them.</summary>
internal static class DBusMatchText
{
    /// <summary>Gets whether a part of the rule fits a signal's.</summary>
    /// <param name="wanted">The rule's part, or <see langword="null"/> for any.</param>
    /// <param name="actual">The signal's.</param>
    /// <returns><see langword="true"/> when it fits.</returns>
    internal static bool Fits(string? wanted, string? actual) => wanted is null || wanted == actual;

    /// <summary>Adds one part of the rule, unless it is <see langword="null"/>.</summary>
    /// <param name="text">The rule so far.</param>
    /// <param name="key">The part's key.</param>
    /// <param name="value">The part's value, which never holds a quote: bus names, paths and member names cannot.</param>
    internal static void Append(StringBuilder text, string key, string? value)
    {
        if (value is null)
        {
            return;
        }

        _ = text.Append(',').Append(key).Append("='").Append(value).Append('\'');
    }
}
