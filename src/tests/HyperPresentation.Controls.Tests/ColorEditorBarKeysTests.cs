// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the bars of a <see cref="ColorEditor"/> take the keys of a slider, the tab order, and the live hex code of a drag.</summary>
public sealed class ColorEditorBarKeysTests
{
    /// <summary>The width of the window the editor is shown in.</summary>
    private const int WindowWidth = 400;

    /// <summary>The height of the window the editor is shown in.</summary>
    private const int WindowHeight = 600;

    /// <summary>How close a share found after a key is to where it should be.</summary>
    private const double Slack = 0.01;

    /// <summary>The share the bars start at.</summary>
    private const float Start = 0.5F;

    /// <summary>The alpha the bars start at.</summary>
    private const int Solid = 255;

    /// <summary>The share an arrow key moves a bar by.</summary>
    private const double Fine = 0.01;

    /// <summary>The share a Page key moves a bar by.</summary>
    private const double Page = 0.1;

    /// <summary>How close the alpha, which is a whole number, is to where it should be.</summary>
    private const double AlphaSlack = 0.02;

    /// <summary>The characters of the longest hex code.</summary>
    private const int BufferSize = 9;

    /// <summary>A buffer too small for any hex code.</summary>
    private const int TooSmall = 4;

    /// <summary>The most strings the interner in the test holds.</summary>
    private const int Capacity = 2;

    /// <summary>The degrees of a full turn.</summary>
    private const double FullTurn = 360;

    /// <summary>The most an alpha is.</summary>
    private const double MostAlpha = 255;

    /// <summary>Verifies each key moves the hue bar as a slider is moved.</summary>
    /// <param name="key">The key.</param>
    /// <param name="expected">The hue as a share of a turn that the key leads to.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Key.Right, Start + Fine)]
    [Arguments(Key.Up, Start + Fine)]
    [Arguments(Key.Left, Start - Fine)]
    [Arguments(Key.Down, Start - Fine)]
    [Arguments(Key.PageUp, Start + Page)]
    [Arguments(Key.PageDown, Start - Page)]
    [Arguments(Key.Home, 0.0)]
    [Arguments(Key.End, 1.0)]
    public async Task HueBar_Key_MovesLikeASlider(Key key, double expected)
    {
        using var editor = new ColorEditor();
        editor.Apply(new((float)(Start * FullTurn), 1, 1), Solid);
        using var driver = Show(editor);
        driver.Host.Focus(editor.Bar);

        var taken = driver.Key(key);

        using (Assert.Multiple())
        {
            await Assert.That(taken).IsTrue();
            await Assert.That(editor.Hsv.Hue / FullTurn).IsEqualTo(expected).Within(Slack);
        }
    }

    /// <summary>Verifies each key moves the alpha bar as a slider is moved.</summary>
    /// <param name="key">The key.</param>
    /// <param name="expected">The alpha as a share that the key leads to.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Key.Right, Start + Fine)]
    [Arguments(Key.Left, Start - Fine)]
    [Arguments(Key.PageUp, Start + Page)]
    [Arguments(Key.PageDown, Start - Page)]
    [Arguments(Key.Home, 0.0)]
    [Arguments(Key.End, 1.0)]
    public async Task AlphaBar_Key_MovesLikeASlider(Key key, double expected)
    {
        using var editor = new ColorEditor { ShowAlpha = true };
        editor.Choose(0x80FF0000);
        using var driver = Show(editor);
        driver.Host.Focus(editor.AlphaBar);

        _ = driver.Key(key);

        await Assert.That(editor.Alpha / MostAlpha).IsEqualTo(expected).Within(AlphaSlack);
    }

    /// <summary>Verifies a key that is not a slider key is left for the tree on a bar.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Bar_OtherKey_IsNotTaken()
    {
        using var editor = new ColorEditor();
        using var driver = Show(editor);
        driver.Host.Focus(editor.Bar);

        await Assert.That(driver.Key(Key.A)).IsFalse();
    }

    /// <summary>Verifies Tab goes from the area to the bar, to the alpha bar, and to the hex field, past the swatch.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Tab_GoesAreaBarAlphaHex()
    {
        using var editor = new ColorEditor { ShowAlpha = true };
        using var driver = Show(editor);
        driver.Host.Focus(editor.Square);

        _ = driver.Key(Key.Tab);
        var bar = driver.Host.Focused;
        _ = driver.Key(Key.Tab);
        var alpha = driver.Host.Focused;
        _ = driver.Key(Key.Tab);
        var hex = driver.Host.Focused;

        using (Assert.Multiple())
        {
            await Assert.That(bar).IsEqualTo(editor.Bar);
            await Assert.That(alpha).IsEqualTo(editor.AlphaBar);
            await Assert.That(hex).IsEqualTo(editor.HexField);
        }
    }

    /// <summary>Verifies the alpha bar is skipped by Tab while it is hidden.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Tab_WithoutAlpha_SkipsTheAlphaBar()
    {
        using var editor = new ColorEditor();
        using var driver = Show(editor);
        driver.Host.Focus(editor.Bar);

        _ = driver.Key(Key.Tab);

        await Assert.That(driver.Host.Focused).IsEqualTo(editor.HexField);
    }

    /// <summary>Verifies the hex field follows every move of a drag, before the press is released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Drag_UpdatesTheHexFieldOnEveryMove()
    {
        using var editor = new ColorEditor();
        using var driver = Show(editor);
        var area = editor.Square.Bounds;
        var middle = WindowPoint.MiddleOf(area);

        _ = driver.Down(middle.X, middle.Y);
        var first = editor.HexField.Text;
        var firstCode = ElementColors.Hex(editor.Color);
        _ = driver.Move(area.Right - 1, area.Y + 1);

        using (Assert.Multiple())
        {
            await Assert.That(first).IsEqualTo(firstCode).Because("the press itself placed the handle");
            await Assert.That(editor.HexField.Text).IsNotEqualTo(first);
            await Assert.That(editor.HexField.Text).IsEqualTo(ElementColors.Hex(editor.Color));
        }
    }

    /// <summary>Verifies the spoken values wait for the release of a drag.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Drag_SpokenValuesWaitForTheRelease()
    {
        using var editor = new ColorEditor();
        using var driver = Show(editor);
        var area = editor.Square.Bounds;
        var before = editor.Square.Label;

        _ = driver.Down(area.Right - 1, area.Y + 1);
        var held = editor.Square.Label;
        _ = driver.Up(area.Right - 1, area.Y + 1);

        using (Assert.Multiple())
        {
            await Assert.That(held).IsEqualTo(before);
            await Assert.That(editor.Square.Label).IsNotEqualTo(before);
        }
    }

    /// <summary>Verifies a hex code is written into a buffer, and a buffer that is too small gets nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WriteHex_FillsTheBufferOrRefuses()
    {
        Span<char> buffer = stackalloc char[BufferSize];
        var solid = ElementColors.WriteHex(0xFF3D6FB6, false, buffer);
        var text = new string(buffer[..solid]);
        var alpha = ElementColors.WriteHex(0x803D6FB6, true, buffer);
        var small = ElementColors.WriteHex(0xFF3D6FB6, true, buffer[..TooSmall]);

        using (Assert.Multiple())
        {
            await Assert.That(text).IsEqualTo("#3D6FB6");
            await Assert.That(alpha).IsEqualTo(BufferSize);
            await Assert.That(small).IsEqualTo(0);
        }
    }

    /// <summary>Verifies the interner gives the same string for the same characters, and starts again when it is full.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Interner_ReusesAndStartsAgain()
    {
        var interner = new TextInterner(Capacity);
        var first = interner.Intern("abc".AsSpan());
        var again = interner.Intern("abc".AsSpan());
        _ = interner.Intern("def".AsSpan());
        var after = interner.Intern("ghi".AsSpan());

        using (Assert.Multiple())
        {
            await Assert.That(again).IsSameReferenceAs(first);
            await Assert.That(after).IsEqualTo("ghi");
        }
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
}
