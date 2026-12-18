// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks where a picture is drawn in an image view: as large as fits, never larger than its pixels, with its shape kept, and centred.</summary>
public sealed class ElementImagesFuzzTests
{
    /// <summary>The largest picture side tried.</summary>
    private const int MostPixels = 400;

    /// <summary>The largest box coordinate or side tried.</summary>
    private const double Reach = 1_000;

    /// <summary>How far a rounded size or place may be from the exact one, in pixels.</summary>
    private const double Rounding = 1;

    /// <summary>The number of halves in a whole.</summary>
    private const double Two = 2;

    /// <summary>Gets a box of any place and a size from nothing up.</summary>
    private static Gen<LayoutRect> Boxes { get; } = Gen.Select(
        Gen.Double[-Reach, Reach],
        Gen.Double[-Reach, Reach],
        Gen.Double[0, Reach],
        Gen.Double[0, Reach],
        static (x, y, width, height) => new LayoutRect(x, y, width, height));

    /// <summary>Verifies that the picture's box never grows past the pixels or the view, keeps the picture's shape to a rounding pixel, and is centred to within a pixel.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Fit_AnyBoxAndPicture_StaysInsideKeepsShapeAndCentres()
    {
        var checkedCases = 0;
        Gen.Select(Boxes, Gen.Int[1, MostPixels], Gen.Int[1, MostPixels]).Sample(
            (box, pixelWidth, pixelHeight) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var fit = ElementImages.Fit(box, pixelWidth, pixelHeight);
                return fit.Width <= pixelWidth + Rounding
                    && fit.Height <= pixelHeight + Rounding
                    && fit.Width <= box.Width + Rounding
                    && fit.Height <= box.Height + Rounding
                    && SameShape(fit, pixelWidth, pixelHeight)
                    && FuzzNumbers.Near(fit.X - box.X, box.X + box.Width - fit.Right, Rounding + Rounding)
                    && FuzzNumbers.Near(fit.Y - box.Y, box.Y + box.Height - fit.Bottom, Rounding + Rounding);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that a view with room for every pixel shows the picture at its own size.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Fit_ABoxWithRoomToSpare_ShowsThePicturePixelForPixel()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, MostPixels], Gen.Int[1, MostPixels], Gen.Double[0, Reach], Gen.Double[0, Reach]).Sample(
            (pixelWidth, pixelHeight, extraWidth, extraHeight) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var fit = ElementImages.Fit(new(0, 0, pixelWidth + extraWidth, pixelHeight + extraHeight), pixelWidth, pixelHeight);
                return FuzzNumbers.Near(fit.Width, pixelWidth) && FuzzNumbers.Near(fit.Height, pixelHeight);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that a picture handed over whole is fitted the same as its pixel sizes, and a missing picture is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Fit_APictureOrItsSides_GiveTheSameBox()
    {
        var checkedCases = 0;
        Gen.Select(Boxes, Gen.Int[1, MostPixels], Gen.Int[1, MostPixels]).Sample(
            (box, pixelWidth, pixelHeight) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var picture = new ImagePixels(pixelWidth, pixelHeight, ReadOnlyMemory<byte>.Empty);
                return ElementImages.Fit(box, picture) == ElementImages.Fit(box, pixelWidth, pixelHeight);
            },
            iter: FuzzCounts.Iterations);

        using (Assert.Multiple())
        {
            await Assert.That(checkedCases).IsGreaterThan(0);
            await Assert.That(static () => ElementImages.Fit(default, null!)).Throws<ArgumentNullException>();
        }
    }

    /// <summary>Checks that a box has the picture's shape, to within the rounding of its sides.</summary>
    /// <param name="fit">The box.</param>
    /// <param name="pixelWidth">The picture's width.</param>
    /// <param name="pixelHeight">The picture's height.</param>
    /// <returns><see langword="true"/> when the shape is kept.</returns>
    private static bool SameShape(in LayoutRect fit, int pixelWidth, int pixelHeight) =>
        Math.Abs((fit.Width * pixelHeight) - (fit.Height * pixelWidth)) <= (Math.Max(pixelWidth, pixelHeight) * Rounding) + (Two * Rounding);
}
