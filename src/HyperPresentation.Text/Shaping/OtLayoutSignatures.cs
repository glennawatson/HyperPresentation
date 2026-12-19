// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;

namespace HyperPresentation.Text.Shaping;

/// <summary>Tells one font's layout tables from another's.</summary>
internal static class OtLayoutSignatures
{
    /// <summary>Writes the caller's feature settings as text, so plans made with different settings are kept apart.</summary>
    /// <param name="features">The settings, or <see langword="null"/>.</param>
    /// <returns>The text; empty when there are no settings.</returns>
    internal static string Signature(IReadOnlyList<FontFeature>? features)
    {
        if (features is not { Count: > 0 })
        {
            return string.Empty;
        }

        var text = new StringBuilder();
        foreach (var feature in features)
        {
            _ = text.Append(feature.Tag).Append('=').Append(feature.Value).Append(',');
        }

        return text.ToString();
    }
}
