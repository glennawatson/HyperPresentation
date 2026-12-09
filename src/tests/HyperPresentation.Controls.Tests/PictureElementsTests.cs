// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks image views and colour pickers.</summary>
public sealed class PictureElementsTests
{
    /// <summary>The viewport's width.</summary>
    private const int Width = 640;

    /// <summary>The viewport's height.</summary>
    private const int Height = 400;

    /// <summary>A picture's width.</summary>
    private const int PictureWidth = 120;

    /// <summary>A picture's height.</summary>
    private const int PictureHeight = 60;

    /// <summary>An opaque red, as premultiplied BGRA read as a little-endian number.</summary>
    private const uint Red = 0xFFD03030;

    /// <summary>Verifies that a picture is fitted inside a smaller box without stretching, and kept at its size in a larger one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Image_FitsWithoutGrowing()
    {
        var image = Solid(PictureWidth, PictureHeight, Red);

        var inLarge = ElementImages.Fit(new(0, 0, Width, Height), image);
        var inNarrow = ElementImages.Fit(new(0, 0, PictureHeight, Height), image);

        await Assert.That(inLarge.Width).IsEqualTo(PictureWidth);
        await Assert.That(inLarge.X).IsEqualTo((Width - PictureWidth) >> 1);
        await Assert.That(inNarrow.Width).IsEqualTo(PictureHeight);
        await Assert.That(inNarrow.Height).IsEqualTo(PictureHeight >> 1);
    }

    /// <summary>Verifies that a picture's pixels reach the frame, and its surface is made once until the picture changes.</summary>
    /// <param name="cancellationToken">Cancels saving the picture.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Image_DrawsAndKeepsItsSurface(CancellationToken cancellationToken)
    {
        using var frame = new CpuFrame(Width, Height);
        var view = new ImageView { Image = Solid(PictureWidth, PictureHeight, Red), Description = "A red block" };
        var root = new Column();
        root.Add(view);
        using var host = await ElementsGallery.DrawAsync(frame, Theming.SoftPalettes.Light, "elements-image.png", root, cancellationToken);
        var first = view.Surface;
        var middle = PixelAt(frame, (int)(view.Bounds.X + (PictureWidth >> 1)), (int)(view.Bounds.Y + (PictureHeight >> 1)));
        Paint(frame, host);
        var again = view.Surface;
        view.Image = Solid(PictureWidth, PictureHeight, Red);
        Paint(frame, host);

        await Assert.That(middle).IsEqualTo(Red);
        await Assert.That(again).IsSameReferenceAs(first);
        await Assert.That(view.Surface).IsNotSameReferenceAs(first);
    }

    /// <summary>Verifies that views without a complete picture draw nothing, and a picture squeezed only in height still draws.</summary>
    /// <param name="cancellationToken">Cancels saving the picture.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Image_SkipsMissingPicturesAndFitsTallOnes(CancellationToken cancellationToken)
    {
        using var frame = new CpuFrame(Width, Height);
        var tall = new ImageView { Image = Solid(1, PictureWidth, Red), Height = PictureHeight };
        var partial = new ImageView { Image = new(PictureWidth, PictureHeight, new byte[sizeof(uint)]), Bounds = new(0, 0, PictureWidth, PictureHeight) };
        var empty = new ImageView { Bounds = new(0, 0, PictureWidth, PictureHeight) };
        var root = new Column();
        root.Add(tall);

        using var host = await ElementsGallery.DrawAsync(frame, Theming.SoftPalettes.Light, "elements-image-missing.png", root, cancellationToken);
        using (var pass = frame.Backend.BeginFrame())
        {
            ElementImages.Draw(pass, host.Look, partial);
            ElementImages.Draw(pass, host.Look, empty);
        }

        await Assert.That(tall.Surface).IsNotNull();
        await Assert.That(partial.Surface).IsNull();
        await Assert.That(empty.Surface).IsNull();
    }

    /// <summary>Verifies that a colour picker chooses by click and by the arrows, signals each choice, and names it for readers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Colors_ChooseByClickAndKeys()
    {
        using var window = new FakeWindow(Width, Height);
        var picker = new ColorPicker();
        using var ui = Open(window, picker);
        var chosen = new List<uint>();
        using var watch = picker.ColorChanged.SubscribeSafe(chosen.Add);

        Click(window, Painting.SwatchPainter.Bounds(ui.Host.Look, picker.Bounds, 1, picker.Columns));
        Press(window, Key.Down);
        Press(window, Key.Right);

        await Assert.That(chosen).IsEquivalentTo([ColorPicker.CalmColors[1], ColorPicker.CalmColors[1 + picker.Columns], ColorPicker.CalmColors[1 + 1 + picker.Columns]]);
        await Assert.That(ElementColors.NameOf(picker)).IsEqualTo(ColorPicker.CalmColorNames[1 + 1 + picker.Columns]);
        await Assert.That(ElementColors.Hex(ColorPicker.CalmColors[1])).IsEqualTo("#3D6FB6");
    }

    /// <summary>Draws a colour picker beside a picture in the soft light scheme.</summary>
    /// <param name="cancellationToken">Cancels saving the picture.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Gallery_DrawsPictures(CancellationToken cancellationToken)
    {
        using var frame = new CpuFrame(Width, Height);
        var picker = new ColorPicker { SelectedColor = ColorPicker.CalmColors[1 + 1] };
        var view = new ImageView { Image = Gradient(PictureWidth + PictureWidth, PictureWidth), Description = "A soft gradient" };
        var row = new Row { Padding = PictureHeight >> 1 >> 1, Spacing = PictureHeight >> 1 >> 1 };
        row.Add(picker);
        row.Add(view);
        var root = new Column();
        root.Add(row);
        using var host = await ElementsGallery.DrawAsync(frame, Theming.SoftPalettes.Light, "elements-pictures.png", root, cancellationToken);

        await Assert.That(picker.Bounds.Width).IsGreaterThan(0);
        await Assert.That(view.Bounds.Width).IsEqualTo(PictureWidth + PictureWidth);
    }

    /// <summary>Makes a picture of one colour.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="bgra">The colour, as premultiplied BGRA read as a little-endian number.</param>
    /// <returns>The picture.</returns>
    private static ImagePixels Solid(int width, int height, uint bgra)
    {
        var pixels = new byte[width * height * sizeof(uint)];
        for (var i = 0; i < pixels.Length; i += sizeof(uint))
        {
            BinaryPrimitives.WriteUInt32LittleEndian(pixels.AsSpan(i), bgra);
        }

        return new(width, height, pixels);
    }

    /// <summary>Makes a picture that runs from the accent blue to a warm sand.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <returns>The picture.</returns>
    private static ImagePixels Gradient(int width, int height)
    {
        var pixels = new byte[width * height * sizeof(uint)];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var color = Theming.ColorMath.Mix(ColorPicker.CalmColors[1], ColorPicker.CalmColors[1 + 1 + 1 + 1 + 1], (x + y) / (double)(width + height));
                BinaryPrimitives.WriteUInt32LittleEndian(pixels.AsSpan(((y * width) + x) * sizeof(uint)), color);
            }
        }

        return new(width, height, pixels);
    }

    /// <summary>Reads a pixel of the frame.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    /// <returns>The pixel, as BGRA read as a little-endian number.</returns>
    private static uint PixelAt(CpuFrame frame, int x, int y)
    {
        var backend = frame.Backend;
        return BinaryPrimitives.ReadUInt32LittleEndian(backend.FramePixels[((y * backend.Stride) + (x * sizeof(uint)))..]);
    }

    /// <summary>Draws a host into a frame again.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="host">The host.</param>
    private static void Paint(CpuFrame frame, ElementHost host)
    {
        using var pass = frame.Backend.BeginFrame();
        ElementPainter.Paint(pass, host);
    }

    /// <summary>Opens a window on one element in a column.</summary>
    /// <param name="window">The window.</param>
    /// <param name="element">The element.</param>
    /// <returns>The running window.</returns>
    private static Hosting.UiWindow Open(FakeWindow window, Element element)
    {
        var column = new Column();
        column.Add(element);
        var ui = Hosting.UiWindow.Attach(window, column, new("Pictures", 0, 0));
        window.Raise(new(WindowEventKind.Exposed, 0, 0, 0, 0));
        return ui;
    }

    /// <summary>Clicks the middle of a box.</summary>
    /// <param name="window">The window.</param>
    /// <param name="bounds">The box.</param>
    private static void Click(FakeWindow window, in LayoutRect bounds)
    {
        var x = (int)(bounds.X + (bounds.Width / (1 + 1)));
        var y = (int)(bounds.Y + (bounds.Height / (1 + 1)));
        window.Raise(new(WindowEventKind.PointerDown, x, y, (uint)PointerButtons.Left, 0));
        window.Raise(new(WindowEventKind.PointerUp, x, y, (uint)PointerButtons.Left, 0));
    }

    /// <summary>Presses a key.</summary>
    /// <param name="window">The window.</param>
    /// <param name="key">The key.</param>
    private static void Press(FakeWindow window, Key key) =>
        window.Raise(new(WindowEventKind.KeyDown, 0, 0, (uint)key, 0));
}
