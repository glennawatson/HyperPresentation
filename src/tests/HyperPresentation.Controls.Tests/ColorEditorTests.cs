// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Theming;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the colour editor's colour, its alpha, its hex field and what it signals.</summary>
public sealed class ColorEditorTests
{
    /// <summary>The colour used by the tests.</summary>
    private const uint Blue = 0xFF3D6FB6;

    /// <summary>The colour used by the tests, half see-through.</summary>
    private const uint HalfBlue = 0x803D6FB6;

    /// <summary>The colour of an editor before anything is chosen.</summary>
    private const uint Black = 0xFF000000;

    /// <summary>The hex code of the colour used by the tests.</summary>
    private const string BlueCode = "#3D6FB6";

    /// <summary>The hex code of the colour used by the tests, half see-through.</summary>
    private const string HalfBlueCode = "#803D6FB6";

    /// <summary>The same hex code in lower case, as a person might type it.</summary>
    private const string TypedCode = "#3d6fb6";

    /// <summary>A hex code that is not whole yet.</summary>
    private const string PartCode = "#3D6";

    /// <summary>A hex code with a different alpha.</summary>
    private const string FaintBlueCode = "#203D6FB6";

    /// <summary>The number of children an editor makes.</summary>
    private const int PartCount = 5;

    /// <summary>A hue chosen for a test.</summary>
    private const float Hue = 200;

    /// <summary>A second hue chosen for a test.</summary>
    private const float OtherHue = 120;

    /// <summary>The alpha of a solid colour.</summary>
    private const int Solid = 255;

    /// <summary>An alpha that a test sets without meaning it.</summary>
    private const int NoAlpha = 0;

    /// <summary>The alpha of a faint colour.</summary>
    private const uint FaintAlpha = 0x40000000;

    /// <summary>The colour used by the tests, with the alpha of <see cref="FaintAlpha"/>.</summary>
    private const uint FaintBlue = 0x403D6FB6;

    /// <summary>The colour of <see cref="FaintBlueCode"/>.</summary>
    private const uint OtherFaintBlue = 0x203D6FB6;

    /// <summary>Verifies a new editor holds black, has its five parts, and shows no alpha bar.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_HoldsBlackWithItsPartsAndNoAlphaBar()
    {
        using var editor = new ColorEditor();

        using (Assert.Multiple())
        {
            await Assert.That(editor.Color).IsEqualTo(Black);
            await Assert.That(editor.ShowAlpha).IsFalse();
            await Assert.That(editor.Children.Count).IsEqualTo(PartCount);
            await Assert.That(editor.AlphaBar.IsVisible).IsFalse();
            await Assert.That(editor.HexField.Text).IsEqualTo("#000000");
            await Assert.That(editor.Preview.IsFocusable).IsFalse();
        }
    }

    /// <summary>Verifies a colour set from code signals nothing, and shows in the hex field and the hue, saturation and value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Color_SetFromCode_SignalsNothingAndShows()
    {
        using var editor = new ColorEditor();
        var heard = new List<uint>();
        using var watch = editor.ColorChanged.SubscribeSafe(heard.Add);

        editor.Color = Blue;

        using (Assert.Multiple())
        {
            await Assert.That(heard).IsEmpty();
            await Assert.That(editor.Color).IsEqualTo(Blue);
            await Assert.That(editor.HexField.Text).IsEqualTo(BlueCode);
            await Assert.That(HsvColors.ToRgb(editor.Hsv)).IsEqualTo(Blue);
        }
    }

    /// <summary>Verifies choosing a colour signals it once, and choosing it again signals nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_SignalsOnlyAChange()
    {
        using var editor = new ColorEditor();
        var heard = new List<uint>();
        using var watch = editor.ColorChanged.SubscribeSafe(heard.Add);

        editor.Choose(Blue);
        editor.Choose(Blue);

        using (Assert.Multiple())
        {
            await Assert.That(heard.Count).IsEqualTo(1);
            await Assert.That(heard[0]).IsEqualTo(Blue);
        }
    }

    /// <summary>Verifies a disabled editor does not take a choice.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_Disabled_ChangesNothing()
    {
        using var editor = new ColorEditor { IsEnabled = false };
        var heard = new List<uint>();
        using var watch = editor.ColorChanged.SubscribeSafe(heard.Add);

        editor.Choose(Blue);
        editor.Apply(new(Hue, 1, 1), NoAlpha);

        using (Assert.Multiple())
        {
            await Assert.That(heard).IsEmpty();
            await Assert.That(editor.Color).IsEqualTo(Black);
        }
    }

    /// <summary>Verifies without the alpha bar a chosen colour is made solid, and with it the alpha is kept.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_AlphaIsKeptOnlyWithTheAlphaBar()
    {
        using var solid = new ColorEditor();
        using var clear = new ColorEditor { ShowAlpha = true };

        solid.Choose(HalfBlue);
        clear.Choose(HalfBlue);

        using (Assert.Multiple())
        {
            await Assert.That(solid.Color).IsEqualTo(Blue);
            await Assert.That(clear.Color).IsEqualTo(HalfBlue);
            await Assert.That(clear.AlphaBar.IsVisible).IsTrue();
            await Assert.That(clear.HexField.Text).IsEqualTo(HalfBlueCode);
        }
    }

    /// <summary>Verifies turning the alpha bar off hides it and writes the hex code without alpha.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShowAlpha_Off_HidesTheBarAndTheAlphaDigits()
    {
        using var editor = new ColorEditor { ShowAlpha = true };
        editor.Color = HalfBlue;

        editor.ShowAlpha = false;

        using (Assert.Multiple())
        {
            await Assert.That(editor.AlphaBar.IsVisible).IsFalse();
            await Assert.That(editor.HexField.Text).IsEqualTo(BlueCode);
        }
    }

    /// <summary>Verifies a whole hex code typed into the field becomes the colour and is signalled, leaving the typed text as it is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HexField_WholeCode_BecomesTheColour()
    {
        using var editor = new ColorEditor();
        var heard = new List<uint>();
        using var watch = editor.ColorChanged.SubscribeSafe(heard.Add);

        Type(editor, TypedCode);

        using (Assert.Multiple())
        {
            await Assert.That(heard.Count).IsEqualTo(1);
            await Assert.That(editor.Color).IsEqualTo(Blue);
            await Assert.That(editor.HexField.Text).IsEqualTo(TypedCode);
        }
    }

    /// <summary>Verifies a half-typed code changes nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HexField_HalfTypedCode_ChangesNothing()
    {
        using var editor = new ColorEditor();
        var heard = new List<uint>();
        using var watch = editor.ColorChanged.SubscribeSafe(heard.Add);

        Type(editor, PartCode);

        using (Assert.Multiple())
        {
            await Assert.That(heard).IsEmpty();
            await Assert.That(editor.Color).IsEqualTo(Black);
        }
    }

    /// <summary>Verifies a code of six digits keeps the alpha when the alpha bar shows, and one of eight sets it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HexField_WithTheAlphaBar_KeepsOrSetsTheAlpha()
    {
        using var editor = new ColorEditor { ShowAlpha = true };
        editor.Color = FaintAlpha;

        Type(editor, BlueCode);
        var kept = editor.Color;
        Type(editor, FaintBlueCode);

        using (Assert.Multiple())
        {
            await Assert.That(kept).IsEqualTo(FaintBlue);
            await Assert.That(editor.Color).IsEqualTo(OtherFaintBlue);
        }
    }

    /// <summary>Verifies a code with alpha typed without the alpha bar gives a solid colour.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HexField_AlphaWithoutTheBar_IsMadeSolid()
    {
        using var editor = new ColorEditor();

        Type(editor, FaintBlueCode);

        await Assert.That(editor.Color).IsEqualTo(Blue);
    }

    /// <summary>Verifies the hue is kept while the colour is a grey, so the hue bar does not jump when the square reaches black.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_Black_KeepsTheHue()
    {
        using var editor = new ColorEditor();
        editor.Apply(new(Hue, 1, 1), Solid);

        editor.Choose(Black);

        await Assert.That(editor.Hsv.Hue).IsEqualTo(Hue);
    }

    /// <summary>Verifies moving the hue while the colour is black redraws without changing the colour.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Apply_HueOnBlack_KeepsTheColourButMovesTheHue()
    {
        using var editor = new ColorEditor();
        var heard = new List<uint>();
        using var watch = editor.ColorChanged.SubscribeSafe(heard.Add);

        editor.Apply(new(OtherHue, 0, 0), Solid);

        using (Assert.Multiple())
        {
            await Assert.That(heard).IsEmpty();
            await Assert.That(editor.Hsv.Hue).IsEqualTo(OtherHue);
        }
    }

    /// <summary>Verifies disposing releases the parts and can be done twice.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_CanBeDoneTwice()
    {
        var editor = new ColorEditor();

        editor.Dispose();
        editor.Dispose();

        await Assert.That(editor.Children.Count).IsEqualTo(PartCount);
    }

    /// <summary>Types a code into an editor's hex field, as the user would.</summary>
    /// <param name="editor">The editor.</param>
    /// <param name="code">The text.</param>
    private static void Type(ColorEditor editor, string code) => editor.HexField.Edit(code, code.Length);
}
