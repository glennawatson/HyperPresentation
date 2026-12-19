// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>Looks through the branches of a host's tree.</summary>
internal static class HostBranches
{
    /// <summary>The least a toast stays, in milliseconds.</summary>
    private const int ToastShortest = 4000;

    /// <summary>The most a toast stays, in milliseconds.</summary>
    private const int ToastLongest = 12_000;

    /// <summary>The milliseconds a toast stays longer for each character.</summary>
    private const int ToastPerCharacter = 60;

    /// <summary>Clears any remembered focus in a suspended stack that pointed into a detached branch.</summary>
    /// <param name="stack">The suspended layers.</param>
    /// <param name="branch">The detached branch.</param>
    internal static void ScrubStack(List<StackedLayer> stack, IElement branch)
    {
        for (var i = 0; i < stack.Count; i++)
        {
            if (IsInBranch(stack[i].Focused, branch))
            {
                stack[i] = stack[i] with { Focused = null };
            }
        }
    }

    /// <summary>Checks whether an element belongs to a detached branch.</summary>
    /// <param name="element">The element to check.</param>
    /// <param name="branch">The branch root.</param>
    /// <returns>Whether the element is in that branch.</returns>
    internal static bool IsInBranch(IElement? element, IElement branch)
    {
        for (var at = element; at is not null; at = at.Parent)
        {
            if (at == branch)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets how long a toast stays: four seconds and a little more for each character, so a long one can be read, up to twelve.</summary>
    /// <param name="text">What it says.</param>
    /// <returns>The time.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal static TimeSpan ReadingTime(string text) =>
        TimeSpan.FromMilliseconds(Math.Min(ToastLongest, ToastShortest + (text.Length * ToastPerCharacter)));
}
