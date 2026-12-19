// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>What an app tells screen readers about an element beyond what the element shows.</summary>
/// <param name="Name">The name spoken in place of the element's own, or empty.</param>
/// <param name="Description">What the element is or holds, or empty.</param>
/// <param name="Hint">What happens when the element is used, or empty.</param>
/// <param name="HeadingLevel">The heading level from 1, or 0 for the element's own.</param>
/// <param name="Landmark">The part of the window the element holds.</param>
/// <param name="IsDecorative">Whether the element says nothing a reader needs, and is left out.</param>
/// <param name="AnnouncesChanges">Whether new words in the element are spoken as they appear.</param>
[DebuggerDisplay("AccessibleHints: {Name}")]
public sealed record AccessibleHints(
    string Name,
    string Description,
    string Hint,
    int HeadingLevel,
    AccessibleLandmark Landmark,
    bool IsDecorative,
    bool AnnouncesChanges)
{
    /// <summary>The deepest heading level every platform has.</summary>
    internal const int DeepestHeading = 6;

    /// <summary>Gets the hints of an element the app says nothing about, which those elements share.</summary>
    public static AccessibleHints None { get; } = new(string.Empty, string.Empty, string.Empty, 0, AccessibleLandmark.None, false, false);
}
