// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>Reads the words a live region shows.</summary>
internal static class LiveRegionWords
{
    /// <summary>Gets the words an element shows now: nothing while it is hidden.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The words.</returns>
    internal static string WordsOf(IElement element) => element switch
    {
        { IsVisible: false } => string.Empty,
        Label label => label.Text,
        InfoBar info => ElementKinds.NameOf(info)!,
        _ => string.Empty,
    };
}
