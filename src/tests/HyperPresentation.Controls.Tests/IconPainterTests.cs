// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Icons;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that controls find the icon of their name among the open screens' icons, and draw it from the baked size without converting anything.</summary>
public sealed class IconPainterTests
{
    /// <summary>The side of the test frame.</summary>
    private const int Side = 48;

    /// <summary>The name of the test icon.</summary>
    private const string Name = "mark";

    /// <summary>The ink the controls draw in, as 0xAARRGGBB.</summary>
    private const uint Ink = 0xFF0000FF;

    /// <summary>Another colour, as 0xAARRGGBB.</summary>
    private const uint Green = 0xFF00FF00;

    /// <summary>The middle of the baked square.</summary>
    private const int Middle = BakedSamples.Medium / (1 + 1);

    /// <summary>Verifies that finding looks in the window's set, and refuses what is empty or missing and arguments that are null.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Find_LooksAmongTheOpenScreensIcons()
    {
        using var frame = new CpuFrame(Side, Side);
        using var set = new IconSet(BakeTarget.Vulkan, frame.Shapes);
        using var lease = set.Open(BakedBytes.Screen("Screen", BakeTarget.Vulkan, [new(Name, BakedSamples.SquareMask(BakeTarget.Vulkan))]));
        var look = TestLook.For(frame.Shapes) with { Icons = set };
        _ = set.TryGet(Name, out var image);

        await Assert.That(IconPainter.Find(look, Name)).IsSameReferenceAs(image);
        await Assert.That(IconPainter.Find(look, "other")).IsNull();
        await Assert.That(IconPainter.Find(look, string.Empty)).IsNull();
        await Assert.That(IconPainter.Find(TestLook.For(frame.Shapes), Name)).IsNull();
        await Assert.That(static () => IconPainter.Find(null!, Name)).Throws<ArgumentNullException>();
        await Assert.That(() => IconPainter.Find(look, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that drawing puts the baked pixels in the square in the colour given, and draws nothing for no icon or no room.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Draw_PutsTheBakedIconInTheSquare()
    {
        using var frame = new CpuFrame(Side, Side);
        var look = TestLook.For(frame.Shapes);
        var image = BakedSamples.Image(true, 1, BakeTarget.Vulkan);
        bool drawn;
        bool bare;
        bool tiny;
        using (var pass = frame.Backend.BeginFrame())
        {
            drawn = IconPainter.Draw(pass, look, image, new(0, 0, BakedSamples.Medium, BakedSamples.Medium), Ink);
            bare = IconPainter.Draw(pass, look, null, new(0, 0, BakedSamples.Medium, BakedSamples.Medium), Ink);
            tiny = IconPainter.Draw(pass, look, image, new(0, 0, 0, BakedSamples.Medium), Ink);
        }

        await Assert.That(drawn).IsTrue();
        await Assert.That(bare).IsFalse();
        await Assert.That(tiny).IsFalse();
        await Assert.That(frame.Pixel(Middle, Middle)).IsEqualTo(Ink);
        await Assert.That(frame.Pixel(0, 0)).IsEqualTo(0U);
        await Assert.That(frame.Shapes.IconCount).IsEqualTo(1);
    }

    /// <summary>Verifies that a size that was not baked is drawn from the next size up and scaled, so the surface is the baked one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Draw_ScalesTheNextBakedSizeDown()
    {
        using var frame = new CpuFrame(Side, Side);
        var look = TestLook.For(frame.Shapes);
        var image = BakedSamples.Image(true, 1, BakeTarget.Vulkan);
        var between = BakedSamples.Small + 1;
        using (var pass = frame.Backend.BeginFrame())
        {
            _ = IconPainter.Draw(pass, look, image, new(0, 0, between, between), Ink);
            _ = IconPainter.Draw(pass, look, image, new(0, 0, BakedSamples.Medium, BakedSamples.Medium), Ink);
        }

        await Assert.That(frame.Shapes.IconCount).IsEqualTo(1);
        await Assert.That(frame.Pixel(Middle, Middle)).IsNotEqualTo(0U);
    }

    /// <summary>Verifies that one surface serves every draw of an icon at a size and colour, and a new colour makes another that letting go frees.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Draw_KeepsOneSurfacePerSizeAndColor()
    {
        using var frame = new CpuFrame(Side, Side);
        using var set = new IconSet(BakeTarget.Vulkan, frame.Shapes);
        var lease = set.Open(BakedBytes.Screen("Screen", BakeTarget.Vulkan, [new(Name, BakedSamples.SquareMask(BakeTarget.Vulkan))]));
        var look = TestLook.For(frame.Shapes) with { Icons = set };
        var image = IconPainter.Find(look, Name);
        using (var pass = frame.Backend.BeginFrame())
        {
            _ = IconPainter.Draw(pass, look, image, new(0, 0, BakedSamples.Medium, BakedSamples.Medium), Ink);
            _ = IconPainter.Draw(pass, look, image, new(BakedSamples.Medium, 0, BakedSamples.Medium, BakedSamples.Medium), Ink);
        }

        var same = frame.Shapes.IconCount;
        using (var pass = frame.Backend.BeginFrame())
        {
            _ = IconPainter.Draw(pass, look, image, new(0, 0, BakedSamples.Medium, BakedSamples.Medium), Green);
        }

        var two = frame.Shapes.IconCount;
        lease.Dispose();

        await Assert.That(same).IsEqualTo(1);
        await Assert.That(two).IsEqualTo(1 + 1);
        await Assert.That(frame.Shapes.IconCount).IsEqualTo(0);
    }

    /// <summary>Verifies that a picture ignores the colour, so one surface serves every colour.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Draw_SharesAPictureBetweenColors()
    {
        using var frame = new CpuFrame(Side, Side);
        var look = TestLook.For(frame.Shapes);
        var image = BakedSamples.Image(false, 1, BakeTarget.Vulkan);
        using (var pass = frame.Backend.BeginFrame())
        {
            _ = IconPainter.Draw(pass, look, image, new(0, 0, BakedSamples.Medium, BakedSamples.Medium), Ink);
            _ = IconPainter.Draw(pass, look, image, new(0, 0, BakedSamples.Medium, BakedSamples.Medium), Green);
        }

        await Assert.That(frame.Shapes.IconCount).IsEqualTo(1);
    }

    /// <summary>Verifies that a null frame or look is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Draw_RefusesMissingParts()
    {
        using var frame = new CpuFrame(Side, Side);
        var look = TestLook.For(frame.Shapes);
        using var pass = frame.Backend.BeginFrame();

        await Assert.That(() => IconPainter.Draw(null!, look, null, new(0, 0, 1, 1), Ink)).Throws<ArgumentNullException>();
        await Assert.That(() => IconPainter.Draw(pass, null!, null, new(0, 0, 1, 1), Ink)).Throws<ArgumentNullException>();
    }
}
