// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Platform.MacOS;

/// <summary>
/// Decides what VoiceOver's actions do to an element of the app: which of the element's own actions a press runs, how far an
/// increment or decrement moves a value, where the element's frame is inside its parent, and how an element names its node. It touches no
/// AppKit object, so the decisions are tested without a Mac.
/// </summary>
/// <remarks>
/// Sources: NSAccessibilityProtocol accessibilityPerformPress, accessibilityPerformIncrement and accessibilityPerformDecrement, which
/// return whether the action was triggered, and accessibilityFrameInParentSpace, which keeps an element's frame right when its parent
/// moves. Part of the native layer: it is internal because only the element class of the bridge asks.
/// </remarks>
[SupportedOSPlatform("macos26.0")]
internal static class MacElementActions
{
    /// <summary>What an element's accessibility identifier starts with, before the number of its node.</summary>
    private const string IdentifierPrefix = "hyperpresentation:";

    /// <summary>The share of a value's range one increment moves it by when the element names no step.</summary>
    private const double DefaultSteps = 10;

    /// <summary>Makes the accessibility identifier of the element of a node, which the element's actions read back.</summary>
    /// <param name="id">The node's number.</param>
    /// <returns>The identifier.</returns>
    internal static string IdentifierOf(int id) => IdentifierPrefix + id.ToString(CultureInfo.InvariantCulture);

    /// <summary>Reads the number of the node an identifier names.</summary>
    /// <param name="identifier">The identifier, or <see langword="null"/>.</param>
    /// <param name="id">Receives the node's number.</param>
    /// <returns><see langword="true"/> when the identifier names a node.</returns>
    internal static bool TryReadId(string? identifier, out int id)
    {
        id = 0;
        return identifier is not null
            && identifier.StartsWith(IdentifierPrefix, StringComparison.Ordinal)
            && int.TryParse(identifier.AsSpan(IdentifierPrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out id);
    }

    /// <summary>Finds the action a press runs: the element's first, which is its default.</summary>
    /// <param name="actions">The names of the element's actions.</param>
    /// <returns>The index of the action, or -1 when the element has none.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int PressIndex(string[] actions)
    {
        ArgumentNullException.ThrowIfNull(actions);
        return actions.Length > 0 ? 0 : -1;
    }

    /// <summary>Finds the number an increment or decrement sets, one step from the current one and kept in the range.</summary>
    /// <param name="value">The element's value, or <see langword="null"/> for an element with none.</param>
    /// <param name="increase">Whether to move up; otherwise down.</param>
    /// <param name="next">Receives the number to set.</param>
    /// <returns><see langword="true"/> when the value is a range that has room to move that way.</returns>
    internal static bool TryStep(AccessibleValue? value, bool increase, out double next)
    {
        next = 0;
        if (value is not { IsRange: true })
        {
            return false;
        }

        var step = value.Step > 0 ? value.Step : (value.Maximum - value.Minimum) / DefaultSteps;
        next = Math.Clamp(increase ? value.Current + step : value.Current - step, value.Minimum, value.Maximum);
        return Math.Abs(next - value.Current) > double.Epsilon;
    }

    /// <summary>Gets a frame relative to its parent's lower left corner, as <c>accessibilityFrameInParentSpace</c> wants it.</summary>
    /// <param name="frame">The element's frame on the screen, in points.</param>
    /// <param name="parent">The parent's frame on the screen, in points.</param>
    /// <returns>The frame in the parent's space.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static CoreGraphicsRect InParent(in CoreGraphicsRect frame, in CoreGraphicsRect parent) =>
        new(frame.X - parent.X, frame.Y - parent.Y, frame.Width, frame.Height);

    /// <summary>Finds the box of a range of an element's text: the caret's box for an empty range at the caret, else the element's own.</summary>
    /// <param name="bounds">The element's bounds.</param>
    /// <param name="caret">The box of the element's caret, or <see langword="null"/> when it has none.</param>
    /// <param name="empty">Whether the range holds no characters.</param>
    /// <returns>The bounds.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static AccessibleBounds BoundsForRange(AccessibleBounds bounds, AccessibleBounds? caret, bool empty) =>
        empty && caret is { } at ? at : bounds;
}
