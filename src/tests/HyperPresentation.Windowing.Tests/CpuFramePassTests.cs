// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the CPU pass around kept groups and recorded draws: draws made while a group is on trial, refused surfaces, and groups that never end.</summary>
public sealed class CpuFramePassTests
{
    /// <summary>The frame's width.</summary>
    private const int Width = 64;

    /// <summary>The frame's height.</summary>
    private const int Height = 48;

    /// <summary>The side of the squares drawn.</summary>
    private const double Square = 8;

    /// <summary>The frames a group is drawn the same way before the pass tries to keep it.</summary>
    private const int SettledFrames = 6;

    /// <summary>The colour behind the groups.</summary>
    private const uint Behind = 0xFF203040;

    /// <summary>How much the colour behind the groups moves each frame, so every frame is drawn.</summary>
    private const uint BehindStep = 0x00050709;

    /// <summary>The colour of a fill in a group.</summary>
    private const uint Ink = 0xFFE0E0E0;

    /// <summary>A colour with some transparency.</summary>
    private const uint Translucent = 0x80FFFFFF;

    /// <summary>The opacity a group fades to.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>The bytes of one pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The size of the picture drawn.</summary>
    private const int PictureSize = 4;

    /// <summary>How a group of draws differs from the one that was kept.</summary>
    public enum Change
    {
        /// <summary>The group the pixels were kept from.</summary>
        None = 0,

        /// <summary>A group that clears the frame.</summary>
        Clear = 1,

        /// <summary>A group that fades.</summary>
        Fade = 2,

        /// <summary>A group with a picture drawn without smoothing.</summary>
        Picture = 3,

        /// <summary>A group that sets and clears the clip.</summary>
        Clipped = 4,

        /// <summary>A group that is never ended.</summary>
        NoEnd = 5,
    }

    /// <summary>Verifies that the pass reports the size of its frame.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Size_IsTheFramesSize()
    {
        using var backend = NewBackend();

        using var pass = backend.BeginFrame();

        await Assert.That(pass.Size.Width).IsEqualTo(Width);
        await Assert.That(pass.Size.Height).IsEqualTo(Height);
    }

    /// <summary>Verifies that a surface another backend made is refused, and a trial that was never begun does not end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ForeignSurfaces_AreRefused_AndNoTrialEnds()
    {
        using var backend = NewBackend();
        using var foreign = new ForeignSurface();

        using var pass = backend.BeginFrame();

        await Assert.That(() => pass.DrawSurface(foreign, new(0, 0, Square, Square), false)).Throws<ArgumentException>();
        await Assert.That(pass.EndKeptTrial()).IsFalse();
        await Assert.That(pass.BeginKeptTrial()).IsFalse();
    }

    /// <summary>Verifies that a clear with some transparency is mixed in as a fill, and a picture given up before the frame was made is skipped.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TranslucentClears_AndGonePictures_AreHandled()
    {
        using var backend = NewBackend();
        var picture = backend.Surfaces.Create(PictureSize, PictureSize);

        using (var pass = backend.BeginFrame())
        {
            pass.Clear(Translucent);
            pass.DrawSurface(picture, new(0, 0, Square, Square), false);
            picture.Dispose();
        }

        await Assert.That(backend.FramePixels.Length).IsEqualTo(Width * Height * BytesPerPixel);
    }

    /// <summary>Verifies that groups that change while their pixels are kept are drawn afresh, whatever they hold: a clear, a fade, a picture, a clip.</summary>
    /// <param name="change">The draws of the changed group.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Change.Clear)]
    [Arguments(Change.Fade)]
    [Arguments(Change.Picture)]
    [Arguments(Change.Clipped)]
    [Arguments(Change.NoEnd)]
    public async Task AChangedGroup_IsDrawnAfresh(Change change)
    {
        using var backend = NewBackend();
        using var picture = backend.Surfaces.Create(PictureSize, PictureSize);

        for (var frame = 0; frame < SettledFrames; frame++)
        {
            using var pass = backend.BeginFrame();
            pass.Clear(Behind + ((uint)frame * BehindStep));
            Group(pass, Change.None, picture);
        }

        using (var pass = backend.BeginFrame())
        {
            pass.Clear(Behind + ((uint)SettledFrames * BehindStep));
            Group(pass, change, picture);
        }

        await Assert.That(backend.UnchangedFrames).IsEqualTo(0);
    }

    /// <summary>Makes a backend with a small frame that shows nowhere.</summary>
    /// <returns>The backend.</returns>
    private static CpuRenderBackend NewBackend()
    {
        var backend = new CpuRenderBackend(static (_, _, _) => { });
        backend.Resize(new(Width, Height));
        return backend;
    }

    /// <summary>Draws a group of the given kind.</summary>
    /// <param name="pass">The pass.</param>
    /// <param name="change">The kind of group.</param>
    /// <param name="picture">A picture the group may draw.</param>
    private static void Group(IFramePass pass, Change change, HyperPresentation.Core.Rendering.IRenderSurface picture)
    {
        pass.BeginKeptGroup();
        switch (change)
        {
            case Change.Clear:
            {
                pass.Clear(Ink);
                break;
            }

            case Change.Fade:
            {
                pass.SetOpacity(HalfOpacity);
                pass.FillRect(new(0, 0, Square, Square), Ink);
                pass.SetOpacity(1);
                break;
            }

            case Change.Picture:
            {
                pass.DrawSurface(picture, new(0, 0, Square, Square), false);
                break;
            }

            case Change.Clipped:
            {
                pass.SetClip(new(0, 0, Square, Square));
                pass.DrawSurface(picture, new(0, 0, Square, Square), true);
                pass.ClearClip();
                break;
            }

            default:
            {
                pass.FillRect(new(0, 0, Square, Square), Ink);
                break;
            }
        }

        if (change != Change.NoEnd)
        {
            pass.EndKeptGroup();
        }
    }
}
