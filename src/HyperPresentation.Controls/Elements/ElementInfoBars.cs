// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Elements;

/// <summary>Measures and places a notice and the actions at its end, and closes it from the keyboard.</summary>
internal static class ElementInfoBars
{
    /// <summary>Gets whether a notice takes the keyboard, which it does for its close button.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when it is a notice that can be closed.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool TakesKeyboard(IElement element) => element is InfoBar { IsClosable: true };

    /// <summary>Closes a notice with Space, Enter or Escape.</summary>
    /// <param name="element">The element the keyboard is on.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    internal static bool Key(IElement element, Key key)
    {
        if (element is not InfoBar { IsClosable: true } info || key is not (Core.Input.Key.Space or Core.Input.Key.Enter or Core.Input.Key.Escape))
        {
            return false;
        }

        info.Close();
        return true;
    }

    /// <summary>Measures a notice: its text, then its actions and close button.</summary>
    /// <param name="look">The look.</param>
    /// <param name="info">The notice.</param>
    /// <returns>The size.</returns>
    internal static ControlSize Measure(ControlLook look, InfoBar info)
    {
        var text = InfoBarPainter.Measure(look, info.Title, info.Message, info.IsClosable);
        var actions = ElementLayout.MeasurePanel(look, info);
        return actions.Width <= 0 ? text : new(text.Width + look.Metrics.Spacing + actions.Width, Math.Max(text.Height, actions.Height + look.Metrics.Spacing));
    }

    /// <summary>Places a notice's actions against its end, before the close button.</summary>
    /// <param name="look">The look.</param>
    /// <param name="info">The notice.</param>
    /// <param name="bounds">Its box.</param>
    internal static void Arrange(ControlLook look, InfoBar info, in LayoutRect bounds)
    {
        var end = info.IsClosable ? InfoBarPainter.CloseBounds(look, bounds).X : bounds.Right - look.Metrics.Padding;
        var width = Math.Min(ActionsWidth(look, info), Math.Max(0, end - bounds.X));
        ElementLayout.ArrangeChildren(look, info, new(end - width, bounds.Y, width, bounds.Height));
    }

    /// <summary>Gets what a notice shows.</summary>
    /// <param name="look">The look.</param>
    /// <param name="info">The notice.</param>
    /// <returns>The face.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static InfoBarFace FaceOf(ControlLook look, InfoBar info) => FaceOf(look, info, ControlState.None);

    /// <summary>Gets what a notice shows in a state.</summary>
    /// <param name="look">The look.</param>
    /// <param name="info">The notice.</param>
    /// <param name="state">Its state; the focus shows on its close button.</param>
    /// <returns>The face.</returns>
    internal static InfoBarFace FaceOf(ControlLook look, InfoBar info, ControlState state)
    {
        var width = ActionsWidth(look, info);
        var actions = width > 0 ? width + look.Metrics.Spacing : 0;
        return new((int)info.Kind, info.Title, info.Message, info.IsClosable) { Actions = actions, IsBand = ElementBars.IsBand(info), Close = ControlState.Flat | (state & ControlState.Focused) };
    }

    /// <summary>Gets the width of a notice's shown actions, from the sizes measured.</summary>
    /// <param name="look">The look.</param>
    /// <param name="info">The notice.</param>
    /// <returns>The width, with the space between them.</returns>
    private static double ActionsWidth(ControlLook look, InfoBar info)
    {
        var children = info.Children;
        var spacing = ElementLayout.SpacingOf(look, info);
        var width = 0.0;
        for (var i = 0; i < children.Count; i++)
        {
            if (children[i].IsVisible)
            {
                width += children[i].ElementState.Desired.Width + (width > 0 ? spacing : 0);
            }
        }

        return width;
    }
}
