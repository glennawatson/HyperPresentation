// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Gives the colour spaces, the hex codes and the colour editor generated input.</summary>
public sealed class ColorFuzzTests
{
    /// <summary>The width of the window an editor is shown in.</summary>
    private const int WindowWidth = 360;

    /// <summary>The height of the window an editor is shown in.</summary>
    private const int WindowHeight = 520;

    /// <summary>The most a channel may differ after a trip through another colour space.</summary>
    private const int ChannelSlack = 1;

    /// <summary>The bits of one channel.</summary>
    private const uint ChannelMask = 0xFF;

    /// <summary>The fewest steps a gesture has.</summary>
    private const int FewestSteps = 1;

    /// <summary>The most steps a gesture has.</summary>
    private const int MostSteps = 20;

    /// <summary>The widest a place in the window is counted.</summary>
    private const int Places = 1000;

    /// <summary>The bits to move red up to its place in a colour.</summary>
    private const int RedShift = 16;

    /// <summary>The bits to move green up to its place in a colour.</summary>
    private const int GreenShift = 8;

    /// <summary>The bits to move alpha up to its place in a colour.</summary>
    private const int AlphaShift = 24;

    /// <summary>The most a hue is, in degrees.</summary>
    private const float MostHue = 360;

    /// <summary>The step that presses.</summary>
    private const int PressStep = 0;

    /// <summary>The step that moves.</summary>
    private const int MoveStep = 1;

    /// <summary>The step that releases.</summary>
    private const int ReleaseStep = 2;

    /// <summary>The step that presses a key on the area.</summary>
    private const int AreaKeyStep = 3;

    /// <summary>The step that presses a key on the bar.</summary>
    private const int BarKeyStep = 4;

    /// <summary>The number of kinds of step.</summary>
    private const int StepKinds = 6;

    /// <summary>The number of models.</summary>
    private const int Models = 3;

    /// <summary>The number of areas.</summary>
    private const int Areas = 2;

    /// <summary>The number of arrow keys.</summary>
    private const int Arrows = 4;

    /// <summary>The key number of the left arrow.</summary>
    private const int LeftNumber = 0;

    /// <summary>The key number of the right arrow.</summary>
    private const int RightNumber = 1;

    /// <summary>The key number of the up arrow.</summary>
    private const int UpNumber = 2;

    /// <summary>Verifies any solid colour comes back from value form and lightness form to within a step of a channel.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyColor_RoundTripsThroughHsvAndHsl()
    {
        var checkedCases = 0;
        Gen.UInt.Sample(
            color =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var hsv = HsvColors.FromArgb(color, 0);
                var solid = color | ColorMath.Opaque;
                return Near(HsvColors.ToRgb(hsv), solid) && Near(HslColors.ToRgb(HslColors.FromHsv(hsv)), solid);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies any numbers, not numbers and out of range shares included, make an opaque colour and shares in range.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyShares_MakeAnOpaqueColour()
    {
        var checkedCases = 0;
        Gen.Float.Select(Gen.Float, Gen.Float).Sample(
            (hue, saturation, value) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var share = new HslColor(hue, saturation, value);
                var hsv = HslColors.ToHsv(share);
                return HsvColors.ToRgb(new(hue, saturation, value)) >> AlphaShift == ChannelMask
                    && HslColors.ToRgb(share) >> AlphaShift == ChannelMask
                    && hsv.Value is >= 0 and <= 1
                    && hsv.Saturation is >= 0 and <= 1;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies any colour's hex code reads back as the same colour, and any text is taken or refused without failing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyHexCode_ReadsBack()
    {
        var checkedCases = 0;
        Gen.UInt.Select(Gen.Bool).Sample(
            (color, withAlpha) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var read = ElementColors.TryParseHex(ElementColors.Hex(color, withAlpha), out var argb, out var hasAlpha);
                return read && hasAlpha == withAlpha && argb == (withAlpha ? color : color | ColorMath.Opaque);
            },
            iter: FuzzCounts.Iterations);
        Gen.String.Sample(
            text =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                _ = ElementColors.TryParseHex(text, out _, out _);
                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations + FuzzCounts.Iterations);
    }

    /// <summary>Verifies any run of presses, drags, keys and chosen colours keeps an editor in any model and area within range.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyGesture_KeepsTheEditorInRange()
    {
        var checkedCases = 0;
        var step = Gen.Select(Gen.Int[0, StepKinds - 1], Gen.Int[0, Places], Gen.Int[0, Places], static (kind, across, down) => new ColorStep(kind, across, down));
        step.List[FewestSteps, MostSteps].Select(Gen.UInt, Gen.Int[0, Models - 1], Gen.Int[0, Areas - 1]).Sample(
            (steps, start, model, area) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return RunGesture(steps, start, (ColorModel)model, (ColorArea)area);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Runs one gesture against an editor and checks it.</summary>
    /// <param name="steps">The steps.</param>
    /// <param name="start">The colour the editor starts at.</param>
    /// <param name="model">The model.</param>
    /// <param name="area">The area.</param>
    /// <returns><see langword="true"/> when the editor stayed in range.</returns>
    private static bool RunGesture(List<ColorStep> steps, uint start, ColorModel model, ColorArea area)
    {
        using var editor = new ColorEditor { Model = model, Area = area, ShowAlpha = (start & 1) == 0 };
        editor.Choose(start);
        var column = new Column();
        column.Add(editor);
        using var driver = new ElementDriver(column, WindowWidth, WindowHeight);
        foreach (var step in steps)
        {
            Run(driver, editor, step);
            driver.Paint();
            if (!InRange(editor))
            {
                return false;
            }
        }

        return editor.ShowAlpha || editor.Color >> AlphaShift == ChannelMask;
    }

    /// <summary>Gets whether an editor's hue, saturation, value and alpha are within their ranges.</summary>
    /// <param name="editor">The editor.</param>
    /// <returns><see langword="true"/> when they are.</returns>
    private static bool InRange(ColorEditor editor)
    {
        var hsv = editor.Hsv;
        return hsv.Hue is >= 0 and <= MostHue && hsv.Saturation is >= 0 and <= 1 && hsv.Value is >= 0 and <= 1 && editor.Alpha is >= 0 and <= (int)ChannelMask;
    }

    /// <summary>Does one step of a gesture.</summary>
    /// <param name="driver">The driver.</param>
    /// <param name="editor">The editor.</param>
    /// <param name="step">The step.</param>
    private static void Run(ElementDriver driver, ColorEditor editor, ColorStep step)
    {
        var x = step.Across * WindowWidth / (double)Places;
        var y = step.Down * WindowHeight / (double)Places;
        switch (step.Kind)
        {
            case PressStep:
            {
                _ = driver.Down(x, y);
                break;
            }

            case MoveStep:
            {
                _ = driver.Move(x, y);
                break;
            }

            case ReleaseStep:
            {
                _ = driver.Up(x, y);
                break;
            }

            case AreaKeyStep:
            {
                driver.Host.Focus(editor.Square);
                _ = driver.Key(KeyAt(step.Across), (step.Down & 1) == 0 ? KeyModifiers.None : KeyModifiers.Shift);
                break;
            }

            case BarKeyStep:
            {
                driver.Host.Focus(editor.Bar);
                _ = driver.Key(KeyAt(step.Down), KeyModifiers.None);
                break;
            }

            default:
            {
                editor.Choose((uint)((step.Across << RedShift) | (step.Down << GreenShift)));
                break;
            }
        }
    }

    /// <summary>Gets one of the four arrow keys.</summary>
    /// <param name="number">A number.</param>
    /// <returns>The key.</returns>
    private static Key KeyAt(int number) => (number % Arrows) switch
    {
        LeftNumber => Key.Left,
        RightNumber => Key.Right,
        UpNumber => Key.Up,
        _ => Key.Down,
    };

    /// <summary>Gets whether two colours are within a step of a channel of each other.</summary>
    /// <param name="left">One colour.</param>
    /// <param name="right">The other.</param>
    /// <returns><see langword="true"/> when they are near.</returns>
    private static bool Near(uint left, uint right) =>
        Math.Abs((int)((left >> RedShift) & ChannelMask) - (int)((right >> RedShift) & ChannelMask)) <= ChannelSlack
        && Math.Abs((int)((left >> GreenShift) & ChannelMask) - (int)((right >> GreenShift) & ChannelMask)) <= ChannelSlack
        && Math.Abs((int)(left & ChannelMask) - (int)(right & ChannelMask)) <= ChannelSlack;
}
