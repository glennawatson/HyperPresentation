// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace HyperPresentation.Controls.Elements;

/// <summary>Applies changes to an element's settings: asks its window for a new frame or new layout when a value changes.</summary>
public static class ElementChanges
{
    /// <summary>Asks the host of an element's tree for a new frame, and new layout when <paramref name="layout"/> is set.</summary>
    /// <param name="element">The element.</param>
    /// <param name="layout">Whether the change can move or resize elements.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Invalidate(IElement element, bool layout)
    {
        if (Owner(element) is not { } host)
        {
            return;
        }

        host.Reader?.Touch(element);
        host.Invalidate(layout);
    }

    /// <summary>Finds the host that owns an element's tree, if the tree is attached.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The host, or <see langword="null"/>.</returns>
    public static ElementHost? Owner(IElement element)
    {
        var top = element;
        while (top.Parent is { } parent)
        {
            top = parent;
        }

        return top.ElementState.Host;
    }

    /// <summary>Gives the value to store for a setting that changes only how an element looks, asking for a new frame when it changed.</summary>
    /// <typeparam name="T">The setting's type.</typeparam>
    /// <param name="element">The element.</param>
    /// <param name="current">The value stored now.</param>
    /// <param name="value">The new value.</param>
    /// <returns>The value to store, which is always <paramref name="value"/>.</returns>
    public static T Paint<T>(IElement element, T current, T value)
    {
        _ = Changed(element, current, value, false);
        return value;
    }

    /// <summary>Gives the value to store for a setting that can move or resize elements, asking for new layout when it changed.</summary>
    /// <typeparam name="T">The setting's type.</typeparam>
    /// <param name="element">The element.</param>
    /// <param name="current">The value stored now.</param>
    /// <param name="value">The new value.</param>
    /// <returns>The value to store, which is always <paramref name="value"/>.</returns>
    public static T Layout<T>(IElement element, T current, T value)
    {
        _ = Changed(element, current, value, true);
        return value;
    }

    /// <summary>
    /// Gives the value to store for an element's visibility, asking for new layout when it changed and loading or letting go of the icons of
    /// the screens in the element: a screen that is hidden holds nothing, and holds its icons again when it is shown.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="current">The value stored now.</param>
    /// <param name="value">The new value.</param>
    /// <returns>The value to store, which is always <paramref name="value"/>.</returns>
    public static bool Visibility(IElement element, bool current, bool value)
    {
        if (Changed(element, current, value, true))
        {
            // The setting is stored before the icons follow it, so they see what the element now is.
            element.ElementState.IsVisible = value;
            ScreenIcons.VisibilityChanged(element);
            ShownFocus.Follow(element);
        }

        return value;
    }

    /// <summary>Sets a field and asks for a new frame when it changed.</summary>
    /// <typeparam name="T">The field's type.</typeparam>
    /// <param name="element">The element that owns the field.</param>
    /// <param name="field">The field.</param>
    /// <param name="value">The new value.</param>
    /// <returns><see langword="true"/> when the value changed.</returns>
    public static bool SetPaint<T>(IElement element, ref T field, T value)
    {
        var changed = Changed(element, field, value, false);
        field = value;
        return changed;
    }

    /// <summary>Sets a field and asks for new layout when it changed.</summary>
    /// <typeparam name="T">The field's type.</typeparam>
    /// <param name="element">The element that owns the field.</param>
    /// <param name="field">The field.</param>
    /// <param name="value">The new value.</param>
    /// <returns><see langword="true"/> when the value changed.</returns>
    public static bool SetLayout<T>(IElement element, ref T field, T value)
    {
        var changed = Changed(element, field, value, true);
        field = value;
        return changed;
    }

    /// <summary>
    /// Makes an element owned by another without adding it to a panel, as a date picker owns its calendar, so the owned element
    /// finds the owner's host.
    /// </summary>
    /// <typeparam name="T">The owned element's type.</typeparam>
    /// <param name="child">The owned element.</param>
    /// <param name="owner">The element that owns it.</param>
    /// <returns><paramref name="child"/>, so the call can sit in a field initializer.</returns>
    public static T Adopt<T>(T child, IElement owner)
        where T : IElement
    {
        child.ElementState.Parent = owner;
        return child;
    }

    /// <summary>Gets the logger of the host an element is in, or a logger that writes nothing when it is in none.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The logger.</returns>
    public static ILogger LoggerOf(IElement element) => Owner(element)?.Logger ?? NullLogger.Instance;

    /// <summary>Keeps a share between 0 and 1; one that is no number counts as the whole.</summary>
    /// <param name="value">The share.</param>
    /// <returns>The share kept.</returns>
    public static double Share(double value) => double.IsNaN(value) ? 1 : Math.Clamp(value, 0, 1);

    /// <summary>Turns a missing text into empty text.</summary>
    /// <param name="value">The text, or <see langword="null"/>.</param>
    /// <returns>The text, or empty.</returns>
    public static string OrEmpty(string? value) => value ?? string.Empty;

    /// <summary>Asks for a new frame or new layout when a value changed.</summary>
    /// <typeparam name="T">The value's type.</typeparam>
    /// <param name="element">The element.</param>
    /// <param name="current">The value stored now.</param>
    /// <param name="value">The new value.</param>
    /// <param name="layout">Whether the change can move or resize elements.</param>
    /// <returns><see langword="true"/> when the value changed.</returns>
    private static bool Changed<T>(IElement element, T current, T value, bool layout)
    {
        // NaN equals NaN under the default comparer, so a NaN size set again asks for nothing.
        if (EqualityComparer<T>.Default.Equals(current, value))
        {
            return false;
        }

        Invalidate(element, layout);
        return true;
    }
}
