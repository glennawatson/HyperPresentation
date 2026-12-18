// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that tool buttons and menu rows draw the icon of their name from the window's icon sets, and fall back to their glyph when no set has it.</summary>
public sealed class NamedIconPaintingTests
{
    /// <summary>The side of the test frame.</summary>
    private const int Side = 96;

    /// <summary>The name of the baked test icon.</summary>
    private const string Name = "mark";

    /// <summary>Verifies that a tool button with no app icon draws the named icon from the icon set in place of its glyph.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToolButton_WithAnIconName_DrawsTheNamedIcon()
    {
        using var withIcons = new CpuFrame(Side, Side);
        using var withoutIcons = new CpuFrame(Side, Side);
        using var set = new IconSet(BakeTarget.Vulkan, withIcons.Shapes);
        using var lease = set.Open(BakedBytes.Screen("Screen", BakeTarget.Vulkan, [new(Name, BakedSamples.SquareMask(BakeTarget.Vulkan))]));
        var named = new ToolButton { IconName = Name, ShowText = false, ElementState = { Bounds = new(0, 0, Side, Side) } };

        using (var pass = withIcons.Backend.BeginFrame())
        {
            ToolButtonPainter.Draw(pass, TestLook.For(withIcons.Shapes) with { Icons = set }, named, ControlState.None);
        }

        using (var pass = withoutIcons.Backend.BeginFrame())
        {
            ToolButtonPainter.Draw(pass, TestLook.For(withoutIcons.Shapes), named, ControlState.None);
        }

        await Assert.That(withIcons.Backend.FramePixels.ToArray().SequenceEqual(withoutIcons.Backend.FramePixels.ToArray())).IsFalse();
        await Assert.That(withIcons.Shapes.IconCount).IsEqualTo(1);
    }

    /// <summary>Verifies that an unticked menu row draws the named icon from the icon set before its text, and a ticked row draws its tick instead.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MenuRow_WithAnIconName_DrawsTheNamedIconUnlessTicked()
    {
        using var frame = new CpuFrame(Side, Side);
        using var set = new IconSet(BakeTarget.Vulkan, frame.Shapes);
        using var lease = set.Open(BakedBytes.Screen("Screen", BakeTarget.Vulkan, [new(Name, BakedSamples.SquareMask(BakeTarget.Vulkan))]));
        var look = TestLook.For(frame.Shapes) with { Icons = set };
        var plain = new MenuRow("Open", string.Empty, false, false) { IconName = Name };
        var ticked = new MenuRow("Open", string.Empty, true, false) { IconName = Name };
        using (var pass = frame.Backend.BeginFrame())
        {
            MenuPainter.Row(pass, look, new(0, 0, Side, look.Metrics.RowHeight), plain, ControlState.None);
        }

        var iconsAfterPlainRow = frame.Shapes.IconCount;
        using (var pass = frame.Backend.BeginFrame())
        {
            MenuPainter.Row(pass, look, new(0, 0, Side, look.Metrics.RowHeight), ticked, ControlState.Checked);
        }

        await Assert.That(iconsAfterPlainRow).IsEqualTo(1);
        await Assert.That(frame.Shapes.IconCount).IsEqualTo(1);
    }

    /// <summary>Verifies that a default menu row has no icon name, no text and no shortcut, never null.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MenuRow_Default_HasEmptyNames()
    {
        var row = default(MenuRow);

        await Assert.That(row.IconName).IsEqualTo(string.Empty);
        await Assert.That(row.Text).IsEqualTo(string.Empty);
        await Assert.That(row.Shortcut).IsEqualTo(string.Empty);
    }
}
