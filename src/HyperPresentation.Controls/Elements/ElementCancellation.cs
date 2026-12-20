// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Sheets;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Elements;

/// <summary>Lets go of a held control whose release will never come: nothing is clicked, dropped or chosen.</summary>
internal static class ElementCancellation
{
    /// <summary>Ends the press and whatever drag it began.</summary>
    /// <param name="host">The host.</param>
    /// <param name="cancelled">The <see cref="WindowEventKind.PointerCancelled"/> event, which a canvas's content is given too.</param>
    /// <returns><see langword="true"/> when a control was held.</returns>
    internal static bool Cancel(ElementHost host, in WindowEvent cancelled)
    {
        if (host.Pressed is not { } held)
        {
            return false;
        }

        host.Pressed = null;
        host.HeldBar = null;
        switch (held)
        {
            case TabView tabs:
            {
                tabs.Drag = null;
                break;
            }

            case Table table:
            {
                table.Resizing = -1;
                break;
            }

            case InkPad pad:
            {
                // What was drawn stays drawn, as it was seen.
                pad.Finish();
                break;
            }

            case Canvas canvas:
            {
                canvas.BarPress = null;
                _ = canvas.Content?.Handle(cancelled, ElementCanvasScrolling.VisibleBox(canvas));
                break;
            }

            case SheetView sheets:
            {
                sheets.Dragging = SheetDrag.None;
                _ = sheets.Overlay?.Handle(cancelled, default);
                break;
            }

            case MediaBar bar:
            {
                bar.IsSeeking = false;
                break;
            }

            default:
            {
                break;
            }
        }

        host.Invalidate(false);
        return true;
    }
}
