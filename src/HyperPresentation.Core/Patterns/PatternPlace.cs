// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Core.Patterns;

/// <summary>What the anchors can ask about a place in a text.</summary>
/// <param name="Visit">A number not used for another place, never 0.</param>
/// <param name="AtStart">Whether nothing comes before.</param>
/// <param name="AtEnd">Whether nothing comes after.</param>
/// <param name="BeforeLastLine">Whether only a line feed comes after.</param>
/// <param name="AtBoundary">Whether a word starts or ends here.</param>
internal readonly record struct PatternPlace(int Visit, bool AtStart, bool AtEnd, bool BeforeLastLine, bool AtBoundary)
{
    /// <summary>Gets whether an anchor holds here.</summary>
    /// <param name="anchor">The anchor.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    internal bool Holds(PatternAnchor anchor) => anchor switch
    {
        PatternAnchor.Start => AtStart,
        PatternAnchor.End => AtEnd || BeforeLastLine,
        PatternAnchor.VeryEnd => AtEnd,
        PatternAnchor.Boundary => AtBoundary,
        _ => !AtBoundary,
    };
}
