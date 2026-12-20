// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that canvas content and a sheet overlay that only draw leave every input to the control that shows them.</summary>
public sealed class InputDefaultsTests
{
    /// <summary>A pointer.</summary>
    private static readonly PointerInput Pointer = new(1, 1, PointerButtons.Left, KeyModifiers.None);

    /// <summary>A key.</summary>
    private static readonly KeyInput Pressed = new(Key.Enter, KeyModifiers.None);

    /// <summary>Verifies that canvas content that only draws uses no input.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CanvasContentThatOnlyDraws_UsesNoInput() =>
        await Assert.That(UsedBy((ICanvasContent)new DrawnOnly())).DoesNotContain(true);

    /// <summary>Verifies that a sheet overlay that only draws uses no input.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SheetOverlayThatOnlyDraws_UsesNoInput() =>
        await Assert.That(UsedBy((ISheetOverlay)new DrawnOnly())).DoesNotContain(true);

    /// <summary>Offers every input to canvas content.</summary>
    /// <param name="content">The content.</param>
    /// <returns>Whether it used each.</returns>
    private static bool[] UsedBy(ICanvasContent content)
    {
        var bounds = new LayoutRect(0, 0, 1, 1);
        content.PointerCancelled(Pointer, bounds);
        return
        [
            content.PointerDown(Pointer, bounds),
            content.PointerMoved(Pointer, bounds),
            content.PointerUp(Pointer, bounds),
            content.Scrolled(default, bounds),
            content.KeyDown(Pressed, bounds),
            content.KeyUp(Pressed, bounds),
            content.TextInput(new(new Rune('a'), KeyModifiers.None), bounds),
        ];
    }

    /// <summary>Offers every input to a sheet overlay.</summary>
    /// <param name="overlay">The overlay.</param>
    /// <returns>Whether it used each.</returns>
    private static bool[] UsedBy(ISheetOverlay overlay)
    {
        var point = new SheetPoint(0, 1, 1);
        overlay.PointerUp(Pointer, point);
        overlay.PointerCancelled(Pointer);
        return [overlay.PointerDown(Pointer, point), overlay.PointerMoved(Pointer, point), overlay.KeyDown(Pressed)];
    }

    /// <summary>Content and an overlay that take no input.</summary>
    private sealed class DrawnOnly : ICanvasContent, ISheetOverlay
    {
        /// <inheritdoc/>
        public bool Paint(IFramePass pass, in CanvasFrame frame) => false;
    }
}
