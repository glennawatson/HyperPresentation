// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Cpu;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks which scalings the cache keeps between frames and when it lets them go: after too long unused, over its size limit, when the picture changes, or when drawn once only.</summary>
public sealed class ScaledCopyCacheEvictionTests
{
    /// <summary>The width and height of the pictures the tests scale.</summary>
    private const int PictureSize = 8;

    /// <summary>The width and height of a scaling a little under the most pixels the cache keeps, about a megabyte of pixels.</summary>
    private const int LargeScaling = 500;

    /// <summary>The width and height of a scaling over the most pixels the cache keeps.</summary>
    private const int TooLargeScaling = 600;

    /// <summary>The width and height of a small scaling.</summary>
    private const int SmallScaling = 4;

    /// <summary>The width and height of the frame the scalings are drawn into.</summary>
    private const int FrameSize = 640;

    /// <summary>More frames than a scaling may go unused.</summary>
    private const int IdleLimitPlusTwo = 602;

    /// <summary>The scalings that together pass the most bytes the cache keeps.</summary>
    private const int ManySurfaces = 20;

    /// <summary>The first picture drawn again in the frame that follows, so the earlier ones are the oldest scalings that no frame draws.</summary>
    private const int FirstKept = 4;

    /// <summary>The bytes of a pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The scalings the cache keeps once the oldest four are dropped: sixteen of a million bytes each is under its limit.</summary>
    private const int KeptAfterTheLimit = 16;

    /// <summary>Verifies that a scaling drawn in two frames is kept while nothing draws it, and dropped once it has gone unused for too many frames.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AScaling_GoesWhenUnusedForTooLong()
    {
        using var cache = new ScaledCopyCache();
        using var picture = new CpuPixelSurface(PictureSize, PictureSize);
        Draw(cache, picture, SmallScaling);
        cache.EndFrame();
        Draw(cache, picture, SmallScaling);
        cache.EndFrame();
        var kept = cache.Count;

        for (var frame = 0; frame < IdleLimitPlusTwo; frame++)
        {
            cache.EndFrame();
        }

        await Assert.That(kept).IsEqualTo(1);
        await Assert.That(cache.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that a scaling drawn in one frame only is dropped by the frame after, and one whose picture was written again while it was off screen is dropped too.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AScaling_GoesWhenDrawnOnceOrWhenItsPictureChanges()
    {
        using var cache = new ScaledCopyCache();
        using var once = new CpuPixelSurface(PictureSize, PictureSize);
        using var changed = new CpuPixelSurface(PictureSize, PictureSize);
        Draw(cache, once, SmallScaling);
        Draw(cache, changed, SmallScaling);
        cache.EndFrame();
        Draw(cache, changed, SmallScaling);
        cache.EndFrame();
        var both = cache.Count;

        Write(changed);
        cache.EndFrame();

        await Assert.That(both).IsEqualTo(1);
        await Assert.That(cache.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that scalings over the size limit are dropped oldest first once the frame that drew them is over, and that when the frame drew them all none can be.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Scalings_PastTheSizeLimitAreDroppedOldestFirst()
    {
        using var cache = new ScaledCopyCache();
        var pictures = new CpuPixelSurface[ManySurfaces];
        for (var i = 0; i < pictures.Length; i++)
        {
            pictures[i] = new(PictureSize, PictureSize);
        }

        try
        {
            DrawAll(cache, pictures, 0);
            cache.EndFrame();
            DrawAll(cache, pictures, 0);
            cache.EndFrame();
            var allDrawn = cache.Count;

            DrawAll(cache, pictures, FirstKept);
            cache.EndFrame();

            await Assert.That(allDrawn).IsEqualTo(ManySurfaces);
            await Assert.That(cache.Count).IsEqualTo(KeptAfterTheLimit);
        }
        finally
        {
            foreach (var picture in pictures)
            {
                picture.Dispose();
            }
        }
    }

    /// <summary>Verifies that a draw that is not smooth, not scaled, empty or too large for the cache is left to the caller.</summary>
    /// <param name="smooth">Whether the draw is smooth.</param>
    /// <param name="width">The width drawn.</param>
    /// <param name="height">The height drawn.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, 4, 4)]
    [Arguments(true, PictureSize, PictureSize)]
    [Arguments(true, 0, 4)]
    [Arguments(true, 4, 0)]
    [Arguments(true, TooLargeScaling, TooLargeScaling)]
    public async Task ADraw_TheCacheCannotKeepIsLeftToTheCaller(bool smooth, int width, int height)
    {
        using var cache = new ScaledCopyCache();
        using var picture = new CpuPixelSurface(PictureSize, PictureSize);
        var frame = new byte[FrameSize * FrameSize * BytesPerPixel];

        var drawn = cache.TryDraw(frame, new(FrameSize, FrameSize, FrameSize * BytesPerPixel), picture, new(0, 0, width, height, smooth, true));

        await Assert.That(drawn).IsFalse();
        await Assert.That(cache.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that a picture that cannot be scaled, because it was let go, fails the draw and leaves nothing kept, the second time too.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task APictureLetGo_FailsAndIsNotKept()
    {
        using var cache = new ScaledCopyCache();
        var picture = new CpuPixelSurface(PictureSize, PictureSize);
        Draw(cache, picture, LargeScaling);
        var kept = cache.Count;
        picture.Dispose();

        await Assert.That(kept).IsEqualTo(1);
        await Assert.That(() => Draw(cache, picture, LargeScaling)).Throws<ObjectDisposedException>();
        await Assert.That(cache.Count).IsEqualTo(0);
        await Assert.That(() => Draw(cache, picture, PictureSize + 1)).Throws<ObjectDisposedException>();
        await Assert.That(cache.Count).IsEqualTo(0);
    }

    /// <summary>Draws a picture scaled into the frame.</summary>
    /// <param name="cache">The cache.</param>
    /// <param name="picture">The picture.</param>
    /// <param name="size">The width and height it is scaled to.</param>
    private static void Draw(ScaledCopyCache cache, CpuPixelSurface picture, int size)
    {
        var frame = new byte[FrameSize * FrameSize * BytesPerPixel];
        _ = cache.TryDraw(frame, new(FrameSize, FrameSize, FrameSize * BytesPerPixel), picture, new(0, 0, size, size, true, true));
    }

    /// <summary>Draws pictures scaled to a large size into one frame.</summary>
    /// <param name="cache">The cache.</param>
    /// <param name="pictures">The pictures.</param>
    /// <param name="first">The first picture to draw; the ones before it are left out of the frame.</param>
    private static void DrawAll(ScaledCopyCache cache, CpuPixelSurface[] pictures, int first)
    {
        for (var i = first; i < pictures.Length; i++)
        {
            Draw(cache, pictures[i], LargeScaling);
        }
    }

    /// <summary>Writes a picture again, so its version changes.</summary>
    /// <param name="picture">The picture.</param>
    private static void Write(CpuPixelSurface picture) =>
        _ = picture.Write(0, static (target, in state) =>
        {
            target.Pixels[state] = 1;
            return true;
        });
}
