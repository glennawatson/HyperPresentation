// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Gives the small colour, backdrop and slider helpers generated input.</summary>
public sealed class PaintHelperFuzzTests
{
    /// <summary>The bits below a colour's alpha.</summary>
    private const int AlphaShift = 24;

    /// <summary>The deepest an element is nested.</summary>
    private const int MostDepth = 4;

    /// <summary>The kinds of panel an element is nested in.</summary>
    private const int Kinds = 3;

    /// <summary>The kind of panel that is a card.</summary>
    private const int CardKind = 0;

    /// <summary>The kind of panel that is a group.</summary>
    private const int GroupKind = 1;

    /// <summary>The side of the frame sliders are drawn on.</summary>
    private const int Side = 64;

    /// <summary>The most ticks along a slider.</summary>
    private const int MostSteps = 5;

    /// <summary>The places along a slider a value is picked from.</summary>
    private const int Shares = 8;

    /// <summary>The handle number that means neither handle.</summary>
    private const int NoHandle = -1;

    /// <summary>The hint of a shortcut field.</summary>
    private const string Hint = "Press a shortcut";

    /// <summary>Verifies any colour's alpha is its top byte.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyColor_HasItsAlphaInTheTopByte()
    {
        var checkedCases = 0;
        Gen.UInt.Sample(
            color =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ColorMath.AlphaOf(color) == color >> AlphaShift;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies an element takes the backdrop of the nearest card or group around it, or else the window's.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNesting_TakesTheNearestBackdrop()
    {
        var checkedCases = 0;
        Gen.Int[0, Kinds - 1].Array[0, MostDepth].Sample(
            kinds =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var frame = new CpuFrame(Side, Side);
                var look = TestLook.For(frame.Shapes);
                var leaf = new Label { Text = "Leaf" };
                IElement inner = leaf;
                var expected = look.Palette.Window.Background;
                for (var i = kinds.Length - 1; i >= 0; i--)
                {
                    IPanel panel = kinds[i] switch
                    {
                        CardKind => new Card(),
                        GroupKind => new Group(),
                        _ => new Column(),
                    };
                    Panels.Add(panel, inner);
                    inner = panel;
                }

                // The panels were wrapped from the last kind outwards, so the last card or group kind is the nearest.
                var nearest = Array.FindLastIndex(kinds, static kind => kind is CardKind or GroupKind);
                if (nearest >= 0)
                {
                    expected = kinds[nearest] == CardKind ? look.Palette.View.Background : SurfacePainter.GroupFill(look);
                }

                return ElementTokens.BackdropOf(look, leaf) == expected;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a point over both handles of a range slider takes the one the keyboard is on, and no hint is empty text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRangePoint_TakesTheHandleUnderIt()
    {
        var checkedCases = 0;
        var share = Gen.Int[0, Shares].Select(static value => value / (double)Shares);
        Gen.Select(share, share, Gen.Bool, Gen.Int[0, Side], Gen.Bool).Sample(
            (lower, upper, upperActive, x, hinted) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var frame = new CpuFrame(Side, Side);
                var look = TestLook.For(frame.Shapes);
                var content = new RangeSliderContent(Math.Min(lower, upper), Math.Max(lower, upper), upperActive, NoHandle, 0);
                LayoutRect bounds = new(0, 0, Side, Side);

                // Both handles at one end say whether the point is on that end.
                var onLower = RangeSliderPainter.HandleAt(look, bounds, content with { Upper = content.Lower }, x) != NoHandle;
                var onUpper = RangeSliderPainter.HandleAt(look, bounds, content with { Lower = content.Upper }, x) != NoHandle;
                var expected = onLower ? 0 : NoHandle;
                if (onUpper && (!onLower || upperActive))
                {
                    expected = 1;
                }

                var hint = hinted ? Hint : string.Empty;
                var field = new ShortcutField { Placeholder = hinted ? Hint : null! };
                return RangeSliderPainter.HandleAt(look, bounds, content, x) == expected && field.Placeholder == hint;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a slider in any state, either way up, paints something.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySlider_Paints()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Double[0, 1], Gen.Bool, Gen.Bool, Gen.Bool, Gen.Int[0, MostSteps]).Sample(
            (fraction, disabled, hovered, vertical, steps) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var frame = new CpuFrame(Side, Side);
                var look = TestLook.For(frame.Shapes);
                var state = (disabled ? ControlState.Disabled : ControlState.None) | (hovered ? ControlState.Hovered : ControlState.None);
                using (var pass = frame.Backend.BeginFrame())
                {
                    SliderPainter.Draw(pass, look, new(0, 0, Side, Side), fraction, state, vertical, steps);
                }

                return frame.Backend.FramePixels.ContainsAnyExcept((byte)0);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }
}
