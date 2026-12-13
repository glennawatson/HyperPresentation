// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>Measures, draws, drives and names a <see cref="StepIndicator"/>.</summary>
internal static class ElementStepIndicators
{
    /// <summary>Gets whether an element is a step indicator, which takes the keyboard.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool Owns(IElement element) => element is StepIndicator;

    /// <summary>Measures a step indicator.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <returns>The size, or <see langword="null"/> for another kind.</returns>
    internal static ControlSize? Measure(ControlLook look, IElement element) =>
        element is StepIndicator steps ? StepIndicatorPainter.Measure(look, steps.Steps) : null;

    /// <summary>Draws a step indicator.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <param name="state">Its state.</param>
    /// <returns><see langword="true"/> when it was a step indicator.</returns>
    internal static bool Draw(IFramePass pass, ControlLook look, IElement element, ControlState state)
    {
        if (element is not StepIndicator steps)
        {
            return false;
        }

        StepIndicatorPainter.Draw(pass, look, steps.Bounds, new(steps.Steps, steps.Current, steps.HoverStep, steps.StepTexts), state);
        return true;
    }

    /// <summary>Goes to the step clicked, when the user can go to it.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <param name="x">The click's x.</param>
    /// <returns><see langword="true"/> when it was a step indicator.</returns>
    internal static bool Click(ControlLook look, IElement element, double x)
    {
        if (element is not StepIndicator steps)
        {
            return false;
        }

        steps.GoTo(StepIndicatorPainter.StepAt(look, steps.Bounds, steps.Steps, x));
        return true;
    }

    /// <summary>Lights the step under the pointer when the user can go to it.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <param name="x">The pointer's x.</param>
    /// <returns><see langword="true"/> when the lit step changed.</returns>
    internal static bool Hover(ControlLook look, IElement element, double x)
    {
        if (element is not StepIndicator steps)
        {
            return false;
        }

        var step = StepIndicatorPainter.StepAt(look, steps.Bounds, steps.Steps, x);
        var lit = steps.CanGoTo(step) ? step : -1;
        if (lit == steps.HoverStep)
        {
            return false;
        }

        steps.HoverStep = lit;
        steps.Invalidate(false);
        return true;
    }

    /// <summary>Puts out the lit step once the pointer leaves.</summary>
    /// <param name="element">The element.</param>
    internal static void Leave(IElement element)
    {
        if (element is StepIndicator steps)
        {
            steps.HoverStep = -1;
        }
    }

    /// <summary>Lets a step indicator use a key: Left goes back a step, Right forward when allowed, Home and End to the first and last steps allowed.</summary>
    /// <param name="element">The element.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    internal static bool Key(IElement element, Key key)
    {
        if (element is not StepIndicator steps)
        {
            return false;
        }

        int? step = key switch
        {
            Core.Input.Key.Left => steps.Current - 1,
            Core.Input.Key.Right => steps.Current + 1,
            Core.Input.Key.Home => 0,
            Core.Input.Key.End => steps.IsLinear ? steps.Current - 1 : steps.Shown - 1,
            _ => null,
        };

        if (step is not { } chosen)
        {
            return false;
        }

        steps.GoTo(chosen);
        return true;
    }

    /// <summary>Gets the role of a step indicator: a list of the steps.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The role, or <see langword="null"/> for another kind.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static AccessibleRole? RoleOf(IElement element) => element is StepIndicator ? AccessibleRole.List : null;

    /// <summary>Gets the name a reader speaks for a step indicator: the step the user is on, or the last once all are done.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The name, or <see langword="null"/> for another kind.</returns>
    internal static string? NameOf(IElement element) => element is StepIndicator { Shown: > 0 } steps ? steps.Steps[Math.Min(steps.Current, steps.Shown - 1)] : null;

    /// <summary>Gets the value a reader follows: the step the user is on, counted from 1.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value, or <see langword="null"/> for another kind.</returns>
    internal static object? ValueOf(IElement element) => element is StepIndicator steps ? steps.Current + 1 : null;
}
