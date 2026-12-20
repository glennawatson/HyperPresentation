// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks how the colour editor is laid out, drawn, driven by pointer and keys, and read by screen readers.</summary>
public sealed class ElementColorEditorsTests
{
    /// <summary>The colour used by the tests.</summary>
    private const uint Blue = 0xFF3D6FB6;

    /// <summary>The colour of an editor before anything is chosen.</summary>
    private const uint Black = 0xFF000000;

    /// <summary>The distance in from an edge that clears the frame drawn on it.</summary>
    private const int Inside = 4;

    /// <summary>A distance from a part's edge that is clearly outside it.</summary>
    private const int Far = 50;

    /// <summary>A spot a few pixels from a corner.</summary>
    private const int Near = 5;

    /// <summary>The side of a box the tests hand a part.</summary>
    private const int Side = 100;

    /// <summary>A share of a range that a press is checked to within.</summary>
    private const double Close = 0.03;

    /// <summary>The share of a range a Shift arrow key moves a handle by.</summary>
    private const double Coarse = 0.1;

    /// <summary>The share of a range an arrow key moves a handle by.</summary>
    private const double Fine = 0.01;

    /// <summary>How close a handle that an arrow key moved is to where it should be.</summary>
    private const double FineSlack = 0.005;

    /// <summary>The share of the range a handle that is started on is at.</summary>
    private const double Start = 0.5;

    /// <summary>The share of the range a handle that is started on is at.</summary>
    private const float StartShare = 0.5F;

    /// <summary>The hue half way along the hue bar.</summary>
    private const double HalfTurn = 180;

    /// <summary>How close the hue of a press on the hue bar is to where it should be, in degrees.</summary>
    private const double HueSlack = 11;

    /// <summary>The alpha half way along the alpha bar.</summary>
    private const double HalfAlpha = 128;

    /// <summary>How close the alpha of a press on the alpha bar is to where it should be.</summary>
    private const double AlphaSlack = 8;

    /// <summary>The hue a Shift arrow key on the hue bar moves by, in degrees.</summary>
    private const double CoarseHue = 36;

    /// <summary>How close that move is to where it should be, in degrees.</summary>
    private const double CoarseHueSlack = 0.5;

    /// <summary>A hue of blue.</summary>
    private const float BlueHue = 240;

    /// <summary>The alpha of a solid colour.</summary>
    private const int Solid = 255;

    /// <summary>The alpha of a half see-through colour, as a number.</summary>
    private const int Half = 0x80;

    /// <summary>The width of the window the editor is shown in.</summary>
    private const int WindowWidth = 400;

    /// <summary>The height of the window the editor is shown in.</summary>
    private const int WindowHeight = 600;

    /// <summary>The channel level above which a colour counts as full.</summary>
    private const uint Full = 240;

    /// <summary>The channel level below which a colour counts as none.</summary>
    private const uint None = 12;

    /// <summary>The rows of controls an editor is at least as tall as.</summary>
    private const int LeastRows = 3;

    /// <summary>The red of the colour used by the tests.</summary>
    private const uint BlueRed = 0x3D;

    /// <summary>Verifies the square sits over the hue bar, which sits over the swatch and the hex field, all as wide as the editor.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Arrange_StacksTheSquareTheHueBarAndTheHexRow()
    {
        using var editor = new ColorEditor();
        using var driver = Show(editor);
        var spacing = driver.Host.Look.Metrics.Spacing;

        using (Assert.Multiple())
        {
            await Assert.That(editor.Square.Bounds.Width).IsEqualTo(editor.Bounds.Width);
            await Assert.That(editor.Bar.Bounds.Y).IsEqualTo(editor.Square.Bounds.Bottom + spacing);
            await Assert.That(editor.Preview.Bounds.Y).IsEqualTo(editor.Bar.Bounds.Bottom + spacing);
            await Assert.That(editor.HexField.Bounds.X).IsEqualTo(editor.Preview.Bounds.Right + spacing);
            await Assert.That(editor.HexField.Bounds.Right).IsEqualTo(editor.Bounds.Right);
            await Assert.That(editor.Preview.Bounds.Width).IsEqualTo(editor.Preview.Bounds.Height);
            await Assert.That(editor.AlphaBar.Bounds.Width).IsEqualTo(0);
            await Assert.That(editor.Bounds.Bottom).IsEqualTo(editor.HexField.Bounds.Bottom);
        }
    }

    /// <summary>Verifies the alpha bar takes its row between the hue bar and the hex row when shown, and the editor grows by it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Arrange_AlphaBar_TakesARowAndGrowsTheEditor()
    {
        using var editor = new ColorEditor();
        using var driver = Show(editor);
        var without = editor.Bounds.Height;

        editor.ShowAlpha = true;
        driver.Layout();

        using (Assert.Multiple())
        {
            await Assert.That(editor.AlphaBar.Bounds.Y).IsGreaterThan(editor.Bar.Bounds.Y);
            await Assert.That(editor.Preview.Bounds.Y).IsGreaterThan(editor.AlphaBar.Bounds.Bottom);
            await Assert.That(editor.Bounds.Height).IsGreaterThan(without);
        }
    }

    /// <summary>Verifies the square takes the room that a taller editor is given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Arrange_TallerEditor_GivesTheSquareTheRoom()
    {
        using var editor = new ColorEditor { Grow = 1 };
        using var driver = Show(editor);
        var before = editor.Square.Bounds.Height;

        driver.Resize(WindowWidth, WindowHeight + WindowHeight);

        await Assert.That(editor.Square.Bounds.Height).IsGreaterThan(before);
    }

    /// <summary>Verifies the editor is measured as a column of its parts, wider than the narrowest button.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Measure_IsAColumnOfTheParts()
    {
        using var editor = new ColorEditor();
        using var driver = Show(editor);
        var look = driver.Host.Look;

        var size = ElementColorEditors.Measure(look, editor);

        using (Assert.Multiple())
        {
            await Assert.That(size.Width).IsGreaterThan(look.Metrics.ButtonMinWidth);
            await Assert.That(size.Height).IsGreaterThan(look.Metrics.ControlHeight * LeastRows);
        }
    }

    /// <summary>Verifies the square is white at its top left, the hue at its top right, and black along the bottom.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_Square_ShowsSaturationAndValue()
    {
        using var editor = new ColorEditor();
        using var driver = Show(editor);
        driver.Paint();
        var square = editor.Square.Bounds;
        var bottom = WindowPoint.At(square, WindowPoint.Half, 1);

        var topLeft = driver.Frame.Pixel((int)square.X + Inside, (int)square.Y + Inside);
        var topRight = driver.Frame.Pixel((int)square.Right - Inside, (int)square.Y + Inside);
        var bottomMiddle = driver.Frame.Pixel((int)bottom.X, (int)square.Bottom - Inside);

        using (Assert.Multiple())
        {
            await Assert.That(RedOf(topLeft)).IsGreaterThan(Full);
            await Assert.That(GreenOf(topLeft)).IsGreaterThan(Full);
            await Assert.That(BlueOf(topLeft)).IsGreaterThan(Full);
            await Assert.That(RedOf(topRight)).IsGreaterThan(Full);
            await Assert.That(GreenOf(topRight)).IsLessThan(None);
            await Assert.That(RedOf(bottomMiddle)).IsLessThan(None);
            await Assert.That(GreenOf(bottomMiddle)).IsLessThan(None);
        }
    }

    /// <summary>Verifies the square is drawn again in the new hue when the hue moves.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_Square_FollowsTheHue()
    {
        using var editor = new ColorEditor();
        using var driver = Show(editor);
        driver.Paint();
        var square = editor.Square.Bounds;

        editor.Apply(new(BlueHue, 0, 0), Solid);
        driver.Paint();
        var pixel = driver.Frame.Pixel((int)square.Right - Inside, (int)square.Y + Inside);

        using (Assert.Multiple())
        {
            await Assert.That(BlueOf(pixel)).IsGreaterThan(Full);
            await Assert.That(RedOf(pixel)).IsLessThan(None);
        }
    }

    /// <summary>Verifies the hue bar runs through the hues, and the alpha bar fades in to the colour.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_Bars_ShowTheHuesAndTheFade()
    {
        using var editor = new ColorEditor { ShowAlpha = true };
        editor.Choose(0x003D6FB6);
        using var driver = Show(editor);
        driver.Paint();
        var hue = WindowPoint.MiddleOf(editor.Bar.Bounds);
        var alpha = editor.AlphaBar.Bounds;

        var middleOfHues = driver.Frame.Pixel((int)hue.X, (int)hue.Y);
        var endOfFade = driver.Frame.Pixel((int)alpha.Right - Inside, (int)WindowPoint.MiddleOf(alpha).Y);

        using (Assert.Multiple())
        {
            await Assert.That(RedOf(middleOfHues)).IsLessThan(None);
            await Assert.That(BlueOf(middleOfHues)).IsGreaterThan(Full);
            await Assert.That(RedOf(endOfFade)).IsBetween(BlueRed - None, BlueRed + None);
        }
    }

    /// <summary>Verifies the swatch shows the colour solid in its middle.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_Preview_ShowsTheColour()
    {
        using var editor = new ColorEditor();
        editor.Choose(Blue);
        using var driver = Show(editor);
        driver.Paint();
        var middle = WindowPoint.MiddleOf(editor.Preview.Bounds);

        await Assert.That(driver.Frame.Pixel((int)middle.X, (int)middle.Y)).IsEqualTo(Blue);
    }

    /// <summary>Verifies an editor with no room draws nothing and does not fail.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_NoRoom_DrawsNothing()
    {
        using var editor = new ColorEditor { ShowAlpha = true };
        using var driver = Show(editor);

        driver.Resize(1, 1);
        driver.Paint();

        await Assert.That(editor.Square.Bounds.Width).IsLessThanOrEqualTo(1);
    }

    /// <summary>Verifies the square and the bars draw nothing, and keep no picture, when the box they are given has no width or no height.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_BoxWithNoWidthOrNoHeight_DrawsNothing()
    {
        using var editor = new ColorEditor { ShowAlpha = true, Model = ColorModel.Rgb };
        using var driver = Show(editor);
        var look = driver.Host.Look;
        var noWidth = new CanvasFrame(new(0, 0, 0, Side), default, look, 0, false);
        var noHeight = new CanvasFrame(new(0, 0, Side, 0), default, look, 0, false);

        using (var pass = driver.Frame.Backend.BeginFrame())
        {
            foreach (var part in new[] { editor.Square, editor.Bar, editor.AlphaBar })
            {
                _ = Content(part).Paint(pass, noWidth);
                _ = Content(part).Paint(pass, noHeight);
            }
        }

        await Assert.That(editor.Model).IsEqualTo(ColorModel.Rgb);
    }

    /// <summary>Verifies a press in the middle of the square sets half the saturation and a share of the value by where it is, and the hex code follows it at once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Press_Square_SetsTheColourAtThatPlace()
    {
        using var editor = new ColorEditor();
        using var driver = Show(editor);
        var heard = new List<uint>();
        using var watch = editor.ColorChanged.SubscribeSafe(heard.Add);
        var square = editor.Square.Bounds;
        var at = WindowPoint.At(square, WindowPoint.Half, WindowPoint.Quarter);
        var handle = driver.Host.Look.Metrics.HandleSize;

        var down = driver.Down(at.X, at.Y);
        var held = driver.Host.Pressed;
        var textWhileHeld = editor.HexField.Text;
        var up = driver.Up(at.X, at.Y);

        using (Assert.Multiple())
        {
            await Assert.That(down).IsTrue();
            await Assert.That(up).IsTrue();
            await Assert.That(held).IsEqualTo(editor.Square);
            await Assert.That((double)editor.Hsv.Saturation).IsEqualTo(Start).Within(Close);
            await Assert.That((double)editor.Hsv.Value).IsEqualTo(1 - ElementColorEditors.Fraction((int)at.Y, square.Y, square.Height, handle)).Within(Close);
            await Assert.That(textWhileHeld).IsEqualTo(ElementColors.Hex(editor.Color)).Because("the hex code follows the drag as it goes");
            await Assert.That(editor.HexField.Text).IsEqualTo(ElementColors.Hex(editor.Color));
            await Assert.That(heard).IsNotEmpty();
            await Assert.That(driver.Host.Pressed).IsNull();
        }
    }

    /// <summary>Verifies a drag keeps following the pointer, and gives the corners of the square their colours.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Drag_Square_FollowsThePointerToTheCorners()
    {
        using var editor = new ColorEditor();
        using var driver = Show(editor);
        var square = editor.Square.Bounds;
        var middle = WindowPoint.MiddleOf(square);

        _ = driver.Down(middle.X, middle.Y);
        var moved = driver.Move(square.Right - 1, square.Y + 1);
        var corner = editor.Hsv;
        _ = driver.Move(square.X - Far, square.Bottom + Far);
        var outside = editor.Hsv;
        _ = driver.Up(square.X, square.Bottom);

        using (Assert.Multiple())
        {
            await Assert.That(moved).IsTrue();
            await Assert.That(corner.Saturation).IsEqualTo(1F);
            await Assert.That(corner.Value).IsEqualTo(1F);
            await Assert.That(outside.Saturation).IsEqualTo(0F);
            await Assert.That(outside.Value).IsEqualTo(0F);
        }
    }

    /// <summary>Verifies the hue bar sets the hue by how far along it the pointer is, and the alpha bar sets the alpha.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Press_Bars_SetTheHueAndTheAlpha()
    {
        using var editor = new ColorEditor { ShowAlpha = true };
        editor.Choose(Blue);
        using var driver = Show(editor);
        var hue = WindowPoint.MiddleOf(editor.Bar.Bounds);
        var alpha = WindowPoint.MiddleOf(editor.AlphaBar.Bounds);

        _ = driver.Down(hue.X, hue.Y);
        _ = driver.Up(hue.X, hue.Y);
        var turned = editor.Hsv.Hue;
        _ = driver.Down(alpha.X, alpha.Y);
        _ = driver.Up(alpha.X, alpha.Y);

        using (Assert.Multiple())
        {
            await Assert.That((double)turned).IsEqualTo(HalfTurn).Within(HueSlack);
            await Assert.That((double)editor.Alpha).IsEqualTo(HalfAlpha).Within(AlphaSlack);
        }
    }

    /// <summary>Verifies a press with another button, a press outside, a move with no press, and a release with no press are not taken.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pointer_OtherButtonOrNoPress_IsNotTaken()
    {
        using var editor = new ColorEditor();
        using var driver = Show(editor);
        var square = editor.Square.Bounds;
        var middle = WindowPoint.MiddleOf(square);
        var x = (int)middle.X;
        var y = (int)middle.Y;
        var content = Content(editor.Square);

        var right = ElementColorEditors.PointerDown(content, new(x, y, PointerButtons.Right, KeyModifiers.None), square);
        var outside = ElementColorEditors.PointerDown(content, new(-1, -1, PointerButtons.Left, KeyModifiers.None), square);
        var moved = ElementColorEditors.PointerMoved(content, new(x, y, PointerButtons.None, KeyModifiers.None), square);
        var released = content.PointerUp(new(x, y, PointerButtons.Left, KeyModifiers.None), square);

        using (Assert.Multiple())
        {
            await Assert.That(right).IsFalse();
            await Assert.That(outside).IsFalse();
            await Assert.That(moved).IsFalse();
            await Assert.That(released).IsFalse();
            await Assert.That(editor.Color).IsEqualTo(Black);
        }
    }

    /// <summary>Verifies a disabled editor takes no press.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Press_Disabled_ChangesNothing()
    {
        using var editor = new ColorEditor();
        using var driver = Show(editor);
        var at = WindowPoint.At(editor.Square.Bounds, WindowPoint.Half, WindowPoint.Quarter);
        editor.IsEnabled = false;

        _ = driver.Down(at.X, at.Y);

        await Assert.That(editor.Color).IsEqualTo(Black);
    }

    /// <summary>Verifies the swatch takes no input.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Preview_TakesNoInput()
    {
        using var editor = new ColorEditor();
        using var driver = Show(editor);
        var preview = editor.Preview.Bounds;

        var taken = ElementColorEditors.PointerDown(Content(editor.Preview), new((int)preview.X + 1, (int)preview.Y + 1, PointerButtons.Left, KeyModifiers.None), preview);

        await Assert.That(taken).IsFalse();
    }

    /// <summary>Verifies a part that is not in a window takes no input, as it cannot know how big its handle is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Handle_NotInAWindow_TakesNothing()
    {
        using var editor = new ColorEditor();

        var taken = ElementColorEditors.PointerDown(Content(editor.Square), new(Near, Near, PointerButtons.Left, KeyModifiers.None), new(0, 0, Side, Side));

        await Assert.That(taken).IsFalse();
    }

    /// <summary>Verifies the arrow keys move the square's handle one step, or ten with Shift.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_Square_MoveTheHandle()
    {
        using var editor = new ColorEditor();
        editor.Apply(new(0, StartShare, StartShare), Solid);
        using var driver = Show(editor);
        driver.Host.Focus(editor.Square);

        var right = driver.Key(Key.Right);
        var saturation = editor.Hsv.Saturation;
        _ = driver.Key(Key.Left, KeyModifiers.Shift);
        var left = editor.Hsv.Saturation;
        _ = driver.Key(Key.Up);
        var up = editor.Hsv.Value;
        _ = driver.Key(Key.Down, KeyModifiers.Shift);
        var down = editor.Hsv.Value;

        using (Assert.Multiple())
        {
            await Assert.That(right).IsTrue();
            await Assert.That((double)saturation).IsEqualTo(Start + Fine).Within(FineSlack);
            await Assert.That((double)left).IsEqualTo(Start + Fine - Coarse).Within(FineSlack);
            await Assert.That((double)up).IsEqualTo(Start + Fine).Within(FineSlack);
            await Assert.That((double)down).IsEqualTo(Start + Fine - Coarse).Within(FineSlack);
        }
    }

    /// <summary>Verifies the keys stop at the ends of the range, and a key that is no arrow is left for the tree.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_StopAtTheEnds_AndLeaveOtherKeys()
    {
        using var editor = new ColorEditor();
        editor.Apply(new(0, 1, 0), Solid);
        using var driver = Show(editor);
        driver.Host.Focus(editor.Square);

        _ = driver.Key(Key.Right, KeyModifiers.Shift);
        _ = driver.Key(Key.Down, KeyModifiers.Shift);
        var other = ElementColorEditors.KeyDown(Content(editor.Square), new(Key.A, KeyModifiers.None));

        using (Assert.Multiple())
        {
            await Assert.That(editor.Hsv.Saturation).IsEqualTo(1F);
            await Assert.That(editor.Hsv.Value).IsEqualTo(0F);
            await Assert.That(other).IsFalse();
        }
    }

    /// <summary>Verifies an editor in no window leaves the arrow keys alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_OutsideAWindow_AreLeft()
    {
        using var editor = new ColorEditor();
        var before = editor.Color;

        var used = ElementColorEditors.KeyDown(Content(editor.Square), new(Key.Right, KeyModifiers.None));

        await Assert.That(used).IsFalse();
        await Assert.That(editor.Color).IsEqualTo(before);
    }

    /// <summary>Verifies the arrow keys on the bars move the hue and the alpha along, in either axis, and stop at the ends.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_Bars_MoveTheHueAndTheAlpha()
    {
        using var editor = new ColorEditor { ShowAlpha = true };
        editor.Choose(0x80FF0000);
        using var driver = Show(editor);
        driver.Host.Focus(editor.Bar);
        _ = driver.Key(Key.Right, KeyModifiers.Shift);
        var turned = editor.Hsv.Hue;
        _ = driver.Key(Key.Up);
        _ = driver.Key(Key.Left, KeyModifiers.Shift);
        _ = driver.Key(Key.Left, KeyModifiers.Shift);
        var floor = editor.Hsv.Hue;
        driver.Host.Focus(editor.AlphaBar);
        _ = driver.Key(Key.Right, KeyModifiers.Shift);
        var raised = editor.Alpha;
        _ = driver.Key(Key.Down, KeyModifiers.Shift);
        _ = driver.Key(Key.Down, KeyModifiers.Shift);
        var lowered = editor.Alpha;

        using (Assert.Multiple())
        {
            await Assert.That((double)turned).IsEqualTo(CoarseHue).Within(CoarseHueSlack);
            await Assert.That(floor).IsEqualTo(0F);
            await Assert.That(raised).IsGreaterThan(Half);
            await Assert.That(lowered).IsLessThan(raised);
        }
    }

    /// <summary>Verifies the names a reader speaks follow the values once a key moves a handle, and the hex field follows too.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_UpdateTheSpokenValuesAndTheHex()
    {
        using var editor = new ColorEditor { ShowAlpha = true };
        editor.Choose(0xFFFF0000);
        using var driver = Show(editor);
        driver.Host.Focus(editor.Square);

        _ = driver.Key(Key.Left, KeyModifiers.Shift);

        using (Assert.Multiple())
        {
            await Assert.That(editor.Square.Label).Contains("Saturation 90%");
            await Assert.That(editor.Square.Label).Contains("brightness 100%");
            await Assert.That(editor.Bar.Label).IsEqualTo("Hue 0 degrees");
            await Assert.That(editor.AlphaBar.Label).IsEqualTo("Alpha 100%");
            await Assert.That(editor.Preview.Label).IsEqualTo($"Colour {editor.HexField.Text}");
            await Assert.That(editor.HexField.Text).IsNotEqualTo("#FFFF0000");
        }
    }

    /// <summary>Verifies the editor reads as a group named by its colour, the square and bars as sliders, and the swatch as an image.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Accessibility_RolesNamesAndValues()
    {
        using var editor = new ColorEditor();
        editor.Choose(Blue);
        using var driver = Show(editor);
        using var tree = ElementAccessibility.Attach(driver.Host);

        var group = tree.Get(tree.IdOf(editor));
        var square = tree.Get(tree.IdOf(editor.Square));
        var preview = tree.Get(tree.IdOf(editor.Preview));

        using (Assert.Multiple())
        {
            await Assert.That(group?.Role).IsEqualTo(AccessibleRole.Group);
            await Assert.That(group?.Name).IsEqualTo("#3D6FB6");
            await Assert.That(group?.Children.Length).IsEqualTo(editor.Children.Count - 1);
            await Assert.That(square?.Role).IsEqualTo(AccessibleRole.Slider);
            await Assert.That(square?.Name).IsEqualTo(editor.Square.Label);
            await Assert.That(preview?.Role).IsEqualTo(AccessibleRole.Image);
            await Assert.That(ElementKinds.Role(editor)).IsEqualTo(AccessibleRole.Group);
            await Assert.That(ElementKinds.ValueOf(editor.Bar)).IsEqualTo(editor.Bar.Label);
        }
    }

    /// <summary>Verifies a key that moves a handle is reported to a screen reader as a change of the focused part's text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Accessibility_AKey_IsReportedAsAChangeOfText()
    {
        using var editor = new ColorEditor();
        using var driver = Show(editor);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var changes = new List<AccessibleChange>();
        using var watch = tree.Changes.SubscribeSafe(changes.Add);
        driver.Host.Focus(editor.Square);
        tree.Sync();

        _ = driver.Key(Key.Right);
        tree.Sync();

        await Assert.That(changes.Select(static change => change.Kind)).Contains(AccessibleChangeKind.Value);
    }

    /// <summary>Puts an editor in a window of a good size.</summary>
    /// <param name="editor">The editor.</param>
    /// <returns>The driver.</returns>
    private static ElementDriver Show(ColorEditor editor)
    {
        var column = new Column();
        column.Add(editor);
        return new(column, WindowWidth, WindowHeight);
    }

    /// <summary>Gets the content of one of an editor's canvases.</summary>
    /// <param name="canvas">The canvas.</param>
    /// <returns>The content.</returns>
    /// <exception cref="InvalidOperationException">The canvas has no editor part.</exception>
    private static ColorEditorContent Content(Canvas canvas) => canvas.Content as ColorEditorContent ?? throw new InvalidOperationException("The canvas has no editor part.");

    /// <summary>Gets a pixel's red.</summary>
    /// <param name="pixel">The pixel.</param>
    /// <returns>The channel.</returns>
    private static uint RedOf(uint pixel) => (pixel >> 16) & 0xFF;

    /// <summary>Gets a pixel's green.</summary>
    /// <param name="pixel">The pixel.</param>
    /// <returns>The channel.</returns>
    private static uint GreenOf(uint pixel) => (pixel >> 8) & 0xFF;

    /// <summary>Gets a pixel's blue.</summary>
    /// <param name="pixel">The pixel.</param>
    /// <returns>The channel.</returns>
    private static uint BlueOf(uint pixel) => pixel & 0xFF;
}
