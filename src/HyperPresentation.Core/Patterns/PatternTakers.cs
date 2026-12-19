// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Generic;

namespace HyperPresentation.Core.Patterns;

/// <summary>Finds which parts of a pattern can take a character.</summary>
internal static class PatternTakers
{
    /// <summary>Gets the different instructions that take a character.</summary>
    /// <param name="steps">The instructions.</param>
    /// <returns>One of each.</returns>
    internal static PatternStep[] Takers(PatternStep[] steps)
    {
        var takers = new List<PatternStep>();
        foreach (var step in steps)
        {
            if (step.Op is PatternOp.Character or PatternOp.Set or PatternOp.Any && !takers.Contains(step))
            {
                takers.Add(step);
            }
        }

        return [.. takers];
    }
}
