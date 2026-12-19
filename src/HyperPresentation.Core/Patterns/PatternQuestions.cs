// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Core.Patterns;

/// <summary>Finds what a pattern asks of the text around it.</summary>
internal static class PatternQuestions
{
    /// <summary>Gets whether a pattern has an anchor of a kind.</summary>
    /// <param name="steps">The instructions.</param>
    /// <param name="anchor">The kind.</param>
    /// <returns><see langword="true"/> when it has.</returns>
    internal static bool Asks(PatternStep[] steps, PatternAnchor anchor)
    {
        foreach (var step in steps)
        {
            if (step.Op == PatternOp.Anchor && step.Value == (int)anchor)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets whether a pattern asks about word boundaries.</summary>
    /// <param name="steps">The instructions.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    internal static bool AsksBoundaries(PatternStep[] steps) => Asks(steps, PatternAnchor.Boundary) || Asks(steps, PatternAnchor.NotBoundary);
}
