// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;

namespace HyperPresentation.Core.Patterns;

/// <summary>
/// Follows the instructions that take no text, in order of preference and with no recursion, to the instructions that take
/// the next character or end a match. Each instruction is visited once for a place in the text.
/// </summary>
internal static class PatternClosure
{
    /// <summary>Adds where one instruction leads to a list.</summary>
    /// <param name="steps">The instructions.</param>
    /// <param name="place">The place in the text, which the anchors are asked about.</param>
    /// <param name="start">The instruction.</param>
    /// <param name="list">The list, in order of preference.</param>
    /// <param name="count">The number already in the list.</param>
    /// <param name="work">The room to work in.</param>
    /// <returns>The number now in the list.</returns>
    internal static int Add(PatternStep[] steps, PatternPlace place, int start, Span<int> list, int count, PatternWork work)
    {
        var stack = work.Stack;
        var seen = work.Seen;
        var depth = 1;
        stack[0] = start;
        while (depth > 0)
        {
            depth--;
            var at = stack[depth];
            if (seen[at] == place.Visit)
            {
                continue;
            }

            seen[at] = place.Visit;
            var step = steps[at];
            switch (step.Op)
            {
                case PatternOp.Jump:
                    {
                        stack[depth] = at + step.First;
                        depth++;
                        break;
                    }

                case PatternOp.Split:
                    {
                        // The preferred way goes on last, so it is followed first.
                        stack[depth] = at + step.Second;
                        stack[depth + 1] = at + step.First;
                        depth += 1 + 1;
                        break;
                    }

                case PatternOp.Anchor:
                    {
                        if (place.Holds((PatternAnchor)step.Value))
                        {
                            stack[depth] = at + 1;
                            depth++;
                        }

                        break;
                    }

                default:
                    {
                        list[count] = at;
                        count++;
                        break;
                    }
            }
        }

        return count;
    }
}
