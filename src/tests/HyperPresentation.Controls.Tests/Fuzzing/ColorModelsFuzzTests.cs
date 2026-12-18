// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks how a colour editor's colour moves to and from the shares of each colour model, whatever the shares and the starting colour.</summary>
public sealed class ColorModelsFuzzTests
{
    /// <summary>The shift of alpha in a colour.</summary>
    private const int AlphaShift = 24;

    /// <summary>The bits that hold a colour's red, green and blue.</summary>
    private const uint ColorBits = 0x00FFFFFF;

    /// <summary>The largest level of one channel.</summary>
    private const int ChannelMax = 255;

    /// <summary>The most a channel may move when the shares are read back and applied again.</summary>
    private const int ChannelSlack = 2;

    /// <summary>The shift of red in a colour.</summary>
    private const int RedShift = 16;

    /// <summary>The shift of green in a colour.</summary>
    private const int GreenShift = 8;

    /// <summary>Gets a share, from well below 0 to well above 1, with the extremes now and then.</summary>
    private static Gen<float> Shares { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Float[-0.5F, 1.5F]),
        (FuzzCounts.Rare, Gen.OneOf(float.NegativeInfinity, float.PositiveInfinity, float.MaxValue, float.MinValue, 0F, 1F)));

    /// <summary>Gets any plane of shares.</summary>
    private static Gen<ColorPlane> Planes { get; } = Gen.Select(Shares, Shares, Shares, static (bar, across, up) => new ColorPlane(bar, across, up));

    /// <summary>Gets a model that is defined, or a number that stands for none.</summary>
    private static Gen<ColorModel> Models { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Enum<ColorModel>()),
        (FuzzCounts.Rare, Gen.Int.Select(static number => (ColorModel)number)));

    /// <summary>Verifies that applying a plane keeps the alpha, and that reading the plane back and applying it again gives the same colour to within a rounding step.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Apply_AnyPlane_KeepsTheAlphaAndSurvivesReadingBack()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Enum<ColorModel>(), Gen.Enum<ColorArea>(), Gen.UInt, Planes).Sample(
            (model, area, start, plane) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var editor = new ColorEditor { Model = model, Area = area, ShowAlpha = true };
                editor.Apply(start);
                var alpha = editor.Color >> AlphaShift;
                ColorModels.Apply(editor, plane);
                var first = editor.Color;
                var read = ColorModels.PlaneOf(editor);
                ColorModels.Apply(editor, read);
                return (first >> AlphaShift) == alpha
                    && InRange(read)
                    && Near(first, editor.Color);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that a plane outside 0 to 1 gives the colour of the plane kept inside it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Apply_APlaneOutsideZeroToOne_GivesTheColourOfTheClampedPlane()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Enum<ColorModel>(), Planes).Sample(
            (model, plane) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var wild = new ColorEditor { Model = model };
                using var tame = new ColorEditor { Model = model };
                ColorModels.Apply(wild, plane);
                ColorModels.Apply(tame, new(Math.Clamp(plane.Bar, 0, 1), Math.Clamp(plane.Across, 0, 1), Math.Clamp(plane.Up, 0, 1)));
                return wild.Color == tame.Color;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that setting the alpha keeps the colour, keeps the alpha inside 0 to 255, and leaves an editor without an alpha bar solid.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ApplyAlpha_AnyAlpha_KeepsTheColourAndClampsTheAlpha()
    {
        var checkedCases = 0;
        Gen.Select(Gen.UInt, FuzzValues.Int).Sample(
            (start, alpha) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var editor = new ColorEditor { ShowAlpha = true };
                using var solid = new ColorEditor();
                editor.Apply(start);
                solid.Apply(start);
                var before = editor.Color & ColorBits;
                ColorModels.ApplyAlpha(editor, alpha);
                ColorModels.ApplyAlpha(solid, alpha);
                return (editor.Color & ColorBits) == before
                    && editor.Color >> AlphaShift == (uint)Math.Clamp(alpha, 0, ChannelMax)
                    && solid.Color >> AlphaShift == ChannelMax;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that the area is a wheel exactly when it asks to be one and the model is not red, green and blue.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task IsWheel_AnyAreaAndModel_NeedsTheWheelAndAHue()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Enum<ColorArea>(), Gen.Enum<ColorModel>()).Sample(
            (area, model) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var editor = new ColorEditor { Area = area, Model = model };
                return ColorModels.IsWheel(editor) == (area == ColorArea.Wheel && model != ColorModel.Rgb);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that the third share is called lightness for the hue, saturation and lightness model and brightness for every other, in lower case and with a capital.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task LevelWords_AnyModel_NameTheThirdShare()
    {
        var checkedCases = 0;
        Models.Sample(
            model =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var word = ColorModels.LevelWord(model);
                var title = ColorModels.LevelTitle(model);
                var expected = model == ColorModel.Hsl ? "lightness" : "brightness";
                return word == expected && title == string.Concat(char.ToUpperInvariant(expected[0]), expected[1..]);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that the pure colour of an editor has full alpha, and is the same for the models that share the value share.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task FullColor_AnyColour_IsOpaqueAndSharedByTheValueModels()
    {
        var checkedCases = 0;
        Gen.UInt.Sample(
            start =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var hsv = new ColorEditor { Model = ColorModel.Hsv };
                using var rgb = new ColorEditor { Model = ColorModel.Rgb };
                using var hsl = new ColorEditor { Model = ColorModel.Hsl };
                hsv.Apply(start);
                rgb.Apply(start);
                hsl.Apply(start);
                return ColorModels.FullColor(hsv) == ColorModels.FullColor(rgb) && ColorModels.FullColor(hsl) >> AlphaShift == ChannelMax;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Checks that every share of a plane is from 0 to 1.</summary>
    /// <param name="plane">The plane.</param>
    /// <returns><see langword="true"/> when each is.</returns>
    private static bool InRange(ColorPlane plane) => plane.Bar is >= 0 and <= 1 && plane.Across is >= 0 and <= 1 && plane.Up is >= 0 and <= 1;

    /// <summary>Checks that two colours differ by no more than a rounding step in any channel.</summary>
    /// <param name="left">The first colour.</param>
    /// <param name="right">The second colour.</param>
    /// <returns><see langword="true"/> when they are that close.</returns>
    private static bool Near(uint left, uint right) =>
        Math.Abs((int)((left >> RedShift) & ChannelMax) - (int)((right >> RedShift) & ChannelMax)) <= ChannelSlack
        && Math.Abs((int)((left >> GreenShift) & ChannelMax) - (int)((right >> GreenShift) & ChannelMax)) <= ChannelSlack
        && Math.Abs((int)(left & ChannelMax) - (int)(right & ChannelMax)) <= ChannelSlack;
}
