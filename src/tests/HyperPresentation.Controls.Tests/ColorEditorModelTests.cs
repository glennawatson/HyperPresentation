// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the colour wheel and the colour models of a <see cref="ColorEditor"/>: how they draw, take a press, take keys and are spoken.</summary>
public sealed class ColorEditorModelTests
{
    /// <summary>The width of the window the editor is shown in.</summary>
    private const int WindowWidth = 400;

    /// <summary>The height of the window the editor is shown in.</summary>
    private const int WindowHeight = 600;

    /// <summary>The hue half way round the wheel, in degrees, found a quarter of a turn from the right, going down.</summary>
    private const double Quarter = 90;

    /// <summary>How close a hue found from a press is to where it should be, in degrees.</summary>
    private const double HueSlack = 4;

    /// <summary>How close a share found from a press is to where it should be.</summary>
    private const double Close = 0.05;

    /// <summary>The channel level above which a colour counts as full.</summary>
    private const uint Full = 240;

    /// <summary>The channel level below which a colour counts as none.</summary>
    private const uint None = 12;

    /// <summary>A distance in from an edge that stays inside the frame drawn on it.</summary>
    private const int Inside = 4;

    /// <summary>The share of a whole at which a handle starts.</summary>
    private const float Half = 0.5F;

    /// <summary>The colour of an editor before anything is chosen.</summary>
    private const uint Black = 0xFF000000;

    /// <summary>A colour with half of each channel but blue.</summary>
    private const uint Teal = 0xFF008080;

    /// <summary>The level of blue at which the plane of red and green is drawn.</summary>
    private const uint BlueLevel = 0x40;

    /// <summary>The share of a turn of a saturated wheel handle that a key moves it.</summary>
    private const double FineKey = 0.01;

    /// <summary>The share a Shift key moves a handle by.</summary>
    private const double CoarseKey = 0.1;

    /// <summary>The share of a range that a handle sits at in the middle.</summary>
    private const double Middle = 0.5;

    /// <summary>How close a handle that a key moved is to where it should be.</summary>
    private const double KeySlack = 0.005;

    /// <summary>The alpha of a solid colour, and the most a channel holds.</summary>
    private const int Solid = 255;

    /// <summary>The number of halves in a whole.</summary>
    private const int Halves = 2;

    /// <summary>Three quarters, as a count of quarters.</summary>
    private const int ThreeQuarters = 3;

    /// <summary>The degrees of a full turn.</summary>
    private const int FullTurn = 360;

    /// <summary>Verifies the model and area start as a square of hue, saturation and value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Defaults_AreAnHsvSquare()
    {
        using var editor = new ColorEditor();

        using (Assert.Multiple())
        {
            await Assert.That(editor.Model).IsEqualTo(ColorModel.Hsv);
            await Assert.That(editor.Area).IsEqualTo(ColorArea.Square);
        }
    }

    /// <summary>Verifies a model the editor is already in is not a change.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Model_SetToTheSameValue_ChangesNothing()
    {
        using var editor = new ColorEditor();
        var label = editor.Square.Label;

        editor.Model = ColorModel.Hsv;
        editor.Area = ColorArea.Square;

        await Assert.That(editor.Square.Label).IsEqualTo(label);
    }

    /// <summary>Verifies the names that are spoken follow the model and the area.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Describe_FollowsTheModelAndTheArea()
    {
        using var editor = new ColorEditor();
        editor.Choose(Teal);

        var square = editor.Square.Label;
        editor.Model = ColorModel.Hsl;
        var lightness = editor.Square.Label;
        editor.Area = ColorArea.Wheel;
        var wheel = editor.Square.Label;
        var wheelBar = editor.Bar.Label;
        editor.Model = ColorModel.Rgb;
        var redGreen = editor.Square.Label;
        var blue = editor.Bar.Label;

        using (Assert.Multiple())
        {
            await Assert.That(square).Contains("brightness");
            await Assert.That(lightness).Contains("lightness");
            await Assert.That(wheel).StartsWith("Hue 180 degrees");
            await Assert.That(wheelBar).StartsWith("Lightness");
            await Assert.That(redGreen).IsEqualTo("Red 0, green 128");
            await Assert.That(blue).IsEqualTo("Blue 128");
        }
    }

    /// <summary>Verifies the wheel is a disc: full at its right edge, and clear outside it at a corner.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_Wheel_IsADiscOfHues()
    {
        using var editor = new ColorEditor { Area = ColorArea.Wheel };
        editor.Choose(0xFFFFFFFF);
        using var driver = Show(editor);
        driver.Paint();
        var area = editor.Square.Bounds;
        var middle = WindowPoint.MiddleOf(area);
        var radius = (int)((Math.Min(area.Width, area.Height) - driver.Host.Look.Metrics.HandleSize) / Halves);

        var centre = driver.Frame.Pixel((int)middle.X, (int)middle.Y);
        var right = driver.Frame.Pixel((int)middle.X + radius - Inside, (int)middle.Y);
        var below = driver.Frame.Pixel((int)middle.X, (int)middle.Y + radius - Inside);

        using (Assert.Multiple())
        {
            await Assert.That((centre >> 16) & 0xFF).IsGreaterThan(None);
            await Assert.That((right >> 16) & 0xFF).IsGreaterThan(Full);
            await Assert.That((right >> 8) & 0xFF).IsLessThan(None + None);
            await Assert.That((below >> 8) & 0xFF).IsGreaterThan(Full);
        }
    }

    /// <summary>Verifies the wheel of lightness is lit white or shaded black, by the bar.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_HslWheel_IsShadedAndLit()
    {
        using var editor = new ColorEditor { Area = ColorArea.Wheel, Model = ColorModel.Hsl };
        editor.Choose(0xFF000000);
        using var driver = Show(editor);
        driver.Paint();
        var middle = WindowPoint.MiddleOf(editor.Square.Bounds);
        var dark = driver.Frame.Pixel((int)middle.X, (int)middle.Y);
        editor.Choose(0xFFFFFFFF);
        driver.Paint();
        var light = driver.Frame.Pixel((int)middle.X, (int)middle.Y);

        using (Assert.Multiple())
        {
            await Assert.That((dark >> 8) & 0xFF).IsLessThan(Full);
            await Assert.That((light >> 8) & 0xFF).IsGreaterThan(Full);
        }
    }

    /// <summary>Verifies the plane of red and green is black at its bottom left and yellow at its top right at no blue.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_RgbPlane_RisesInRedAndGreen()
    {
        using var editor = new ColorEditor { Model = ColorModel.Rgb };
        editor.Choose(0xFF808000);
        using var driver = Show(editor);
        driver.Paint();
        var area = editor.Square.Bounds;

        var bottomLeft = driver.Frame.Pixel((int)area.X + Inside, (int)area.Bottom - Inside);
        var topRight = driver.Frame.Pixel((int)area.Right - Inside, (int)area.Y + Inside);

        using (Assert.Multiple())
        {
            await Assert.That((bottomLeft >> 16) & 0xFF).IsLessThan(None);
            await Assert.That((bottomLeft >> 8) & 0xFF).IsLessThan(None);
            await Assert.That(bottomLeft & 0xFF).IsLessThan(None);
            await Assert.That((topRight >> 16) & 0xFF).IsGreaterThan(Full);
            await Assert.That((topRight >> 8) & 0xFF).IsGreaterThan(Full);
            await Assert.That(topRight & 0xFF).IsLessThan(None);
        }
    }

    /// <summary>Verifies the bar of lightness runs black to white, and the bar of blue runs from none to full.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_Bars_RunTheLevel()
    {
        using var editor = new ColorEditor { Area = ColorArea.Wheel, Model = ColorModel.Hsl };
        editor.Choose(0xFF808080);
        using var driver = Show(editor);
        driver.Paint();
        var bar = editor.Bar.Bounds;
        var row = (int)WindowPoint.MiddleOf(bar).Y;
        var lightEnd = driver.Frame.Pixel((int)bar.Right - Inside, row);
        editor.Model = ColorModel.Rgb;
        editor.Choose(0xFF000000);
        driver.Paint();
        var blueEnd = driver.Frame.Pixel((int)bar.Right - Inside, row);
        var blueStart = driver.Frame.Pixel((int)bar.X + Inside, row);

        using (Assert.Multiple())
        {
            await Assert.That(lightEnd & 0xFF).IsGreaterThan(Full);
            await Assert.That(blueEnd & 0xFF).IsGreaterThan(Full);
            await Assert.That(blueStart & 0xFF).IsLessThan(None);
        }
    }

    /// <summary>Verifies a press on the wheel sets the hue from the angle and the saturation from how far out it is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Press_Wheel_SetsHueAndSaturation()
    {
        using var editor = new ColorEditor { Area = ColorArea.Wheel };
        using var driver = Show(editor);
        var area = editor.Square.Bounds;
        var middle = WindowPoint.MiddleOf(area);
        var halfway = Math.Min(area.Width, area.Height) / Halves / Halves;

        _ = driver.Down(middle.X, middle.Y + halfway);
        _ = driver.Up(middle.X, middle.Y + halfway);

        using (Assert.Multiple())
        {
            await Assert.That((double)editor.Hsv.Hue).IsEqualTo(Quarter).Within(HueSlack);
            await Assert.That((double)editor.Hsv.Saturation).IsEqualTo(Middle).Within(Close + Close);
        }
    }

    /// <summary>Verifies the wheel's bar sets the value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Press_WheelBar_SetsTheValue()
    {
        using var editor = new ColorEditor { Area = ColorArea.Wheel };
        editor.Apply(new(0, 1, 1), Solid);
        using var driver = Show(editor);
        var at = WindowPoint.MiddleOf(editor.Bar.Bounds);

        _ = driver.Down(at.X, at.Y);
        _ = driver.Up(at.X, at.Y);

        await Assert.That((double)editor.Hsv.Value).IsEqualTo(Middle).Within(Close);
    }

    /// <summary>Verifies a press on the plane of red and green sets those channels, and on the bar sets blue.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Press_Rgb_SetsTheChannels()
    {
        using var editor = new ColorEditor { Model = ColorModel.Rgb };
        using var driver = Show(editor);
        var area = WindowPoint.MiddleOf(editor.Square.Bounds);
        var bar = WindowPoint.MiddleOf(editor.Bar.Bounds);

        _ = driver.Down(area.X, area.Y);
        _ = driver.Up(area.X, area.Y);
        var plane = editor.Color;
        _ = driver.Down(bar.X, bar.Y);
        _ = driver.Up(bar.X, bar.Y);

        using (Assert.Multiple())
        {
            await Assert.That(Share((plane >> 16) & 0xFF)).IsEqualTo(Middle).Within(Close);
            await Assert.That(Share((plane >> 8) & 0xFF)).IsEqualTo(Middle).Within(Close);
            await Assert.That(Share(editor.Color & 0xFF)).IsEqualTo(Middle).Within(Close);
        }
    }

    /// <summary>Verifies a press on the square in lightness sets the lightness, and the colour keeps its hue.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Press_HslSquare_SetsLightness()
    {
        using var editor = new ColorEditor { Model = ColorModel.Hsl };
        editor.Apply(new((float)Quarter, 1, 1), Solid);
        using var driver = Show(editor);
        var at = WindowPoint.At(editor.Square.Bounds, 1, WindowPoint.Half);

        _ = driver.Down(at.X, at.Y);
        _ = driver.Up(at.X, at.Y);
        var hsv = editor.Hsv;

        using (Assert.Multiple())
        {
            await Assert.That((double)hsv.Hue).IsEqualTo(Quarter).Within(HueSlack);
            await Assert.That((double)hsv.Value).IsEqualTo(1).Within(Close);
        }
    }

    /// <summary>Verifies the keys move a wheel handle round, and out, and the hue wraps.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_Wheel_TurnAndMoveOut()
    {
        using var editor = new ColorEditor { Area = ColorArea.Wheel };
        editor.Apply(new(0, Half, 1), Solid);
        using var driver = Show(editor);
        driver.Host.Focus(editor.Square);

        _ = driver.Key(Key.Left);
        var wrapped = editor.Hsv.Hue;
        _ = driver.Key(Key.Right, KeyModifiers.Shift);
        var turned = editor.Hsv.Hue;
        _ = driver.Key(Key.Up);
        var out1 = editor.Hsv.Saturation;

        using (Assert.Multiple())
        {
            await Assert.That((double)wrapped).IsGreaterThan(Quarter * ThreeQuarters);
            await Assert.That((double)turned).IsEqualTo(((1 - FineKey + CoarseKey) % 1) * FullTurn).Within(HueSlack);
            await Assert.That((double)out1).IsEqualTo(Middle + FineKey).Within(KeySlack);
        }
    }

    /// <summary>Verifies the keys on the bar of a wheel move the value, and on RGB move the blue.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_Bar_MovesTheThirdShare()
    {
        using var editor = new ColorEditor { Area = ColorArea.Wheel };
        editor.Apply(new(0, 1, Half), Solid);
        using var driver = Show(editor);
        driver.Host.Focus(editor.Bar);
        _ = driver.Key(Key.Right, KeyModifiers.Shift);
        var value = editor.Hsv.Value;
        editor.Model = ColorModel.Rgb;
        editor.Choose(0xFF000000);
        _ = driver.Key(Key.Right, KeyModifiers.Shift);

        using (Assert.Multiple())
        {
            await Assert.That((double)value).IsEqualTo(Middle + CoarseKey).Within(KeySlack);
            await Assert.That(Share(editor.Color & 0xFF)).IsEqualTo(CoarseKey).Within(KeySlack);
        }
    }

    /// <summary>Verifies the RGB model has no wheel, so a wheel area shows a square.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Rgb_WithAWheelArea_ShowsASquare()
    {
        using var editor = new ColorEditor { Area = ColorArea.Wheel, Model = ColorModel.Rgb };
        using var driver = Show(editor);
        driver.Paint();

        await Assert.That(editor.Square.Label).StartsWith("Red");
    }

    /// <summary>Verifies a tiny wheel with no room for a disc draws nothing and fails nowhere.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_WheelWithNoRoom_DrawsNothing()
    {
        using var editor = new ColorEditor { Area = ColorArea.Wheel };
        using var driver = Show(editor);

        driver.Resize(1, 1);
        driver.Paint();

        await Assert.That(editor.Square.Bounds.Width).IsLessThanOrEqualTo(1);
    }

    /// <summary>Verifies a disabled editor takes no channels from a press in the RGB model.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Apply_Channels_WhenDisabled_ChangesNothing()
    {
        using var editor = new ColorEditor { Model = ColorModel.Rgb, IsEnabled = false };

        editor.Apply(Teal);

        await Assert.That(editor.Color).IsEqualTo(Black);
    }

    /// <summary>Verifies a wheel with no radius has no saturation anywhere.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Wheel_WithNoRadius_HasNoSaturation()
    {
        var wheel = new ColorWheel(0, 0, 0);

        await Assert.That(wheel.SaturationAt(Halves, Halves)).IsEqualTo(0);
    }

    /// <summary>Verifies the blue the plane is drawn at is the editor's blue.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_RgbPlane_UsesTheBlueOfTheColour()
    {
        using var editor = new ColorEditor { Model = ColorModel.Rgb };
        editor.Choose(0xFF000000 | BlueLevel);
        using var driver = Show(editor);
        driver.Paint();
        var area = editor.Square.Bounds;

        var pixel = driver.Frame.Pixel((int)area.Right - Inside, (int)area.Bottom - Inside);

        await Assert.That(pixel & 0xFF).IsBetween(BlueLevel - None, BlueLevel + None);
    }

    /// <summary>Gets a channel as a share of the most it holds.</summary>
    /// <param name="channel">The channel level.</param>
    /// <returns>The share, from 0 to 1.</returns>
    private static double Share(uint channel) => (double)channel / Solid;

    /// <summary>Puts an editor in a window of a good size.</summary>
    /// <param name="editor">The editor.</param>
    /// <returns>The driver.</returns>
    private static ElementDriver Show(ColorEditor editor)
    {
        var column = new Column();
        column.Add(editor);
        return new(column, WindowWidth, WindowHeight);
    }
}
