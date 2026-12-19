// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Icons;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the colours a theme gives icons by name: how a tone picks the colour an icon is drawn in, and that a screen's tones reach its icons.</summary>
public sealed class IconTonesTests
{
    /// <summary>The side of the test frame.</summary>
    private const int Side = 48;

    /// <summary>The ink controls draw in, as 0xAARRGGBB.</summary>
    private const uint Ink = 0xFF0000FF;

    /// <summary>The ink a half see-through control draws in, as 0xAARRGGBB.</summary>
    private const uint HalfInk = 0x800000FFU;

    /// <summary>The colour of the first tone in the tests, as 0xAARRGGBB.</summary>
    private const uint GreenColour = 0xFF22AA22U;

    /// <summary>The colour of the second tone in the tests, as 0xAARRGGBB.</summary>
    private const uint RedColour = 0xFFAA2222U;

    /// <summary>The name of the first tone.</summary>
    private const string Green = "green";

    /// <summary>The name of the second tone.</summary>
    private const string Red = "red";

    /// <summary>The middle of the baked square.</summary>
    private const int Middle = BakedSamples.Medium / (1 + 1);

    /// <summary>The tones the tests give a palette.</summary>
    private static readonly IconTones Custom = IconTones.Of([new(Green, GreenColour), new(Red, RedColour)]);

    /// <summary>Verifies that tones are found by name in any casing, that a name with no colour finds nothing, and that the tones do not follow the dictionary they were made from.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Of_FindsToneNamesInAnyCasing_AndCopiesWhatItIsGiven()
    {
        Dictionary<string, uint> source = new() { [Green] = GreenColour };
        var tones = IconTones.Of(source);
        source[Green] = RedColour;
        var found = tones.TryFind("GREEN", out var colour);
        var missing = tones.TryFind(Red, out var none);

        await Assert.That(found).IsTrue();
        await Assert.That(colour).IsEqualTo(GreenColour);
        await Assert.That(missing).IsFalse();
        await Assert.That(none).IsEqualTo(0U);
        await Assert.That(tones.Count).IsEqualTo(1);
        await Assert.That(IconTones.None.Count).IsEqualTo(0);
        await Assert.That(static () => IconTones.Of(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => tones.TryFind(null!, out _)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that a palette gives icons no colours unless it was given tones, and refuses none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Palette_Tones_AreNoneUnlessGiven()
    {
        var plain = SoftPalettes.Light;
        var own = plain with { Tones = Custom };

        await Assert.That(plain.Tones).IsSameReferenceAs(IconTones.None);
        await Assert.That(own.Tones).IsSameReferenceAs(Custom);
        await Assert.That(() => plain with { Tones = null! }).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that an icon of a tone is drawn in the tone's colour with the text colour's alpha, and that no tone, an unknown tone or a disabled control keeps the text colour.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToneInk_UsesTheTonesColourUnlessNoneOrDisabled()
    {
        var palette = SoftPalettes.Light with { Tones = Custom };
        var plain = BakedSamples.Image(true, 1, BakeTarget.Vulkan);
        var green = Toned(Green);
        var unknown = Toned("sparkle");

        await Assert.That(IconPainter.ToneInk(palette, green, Ink)).IsEqualTo(GreenColour);
        await Assert.That(IconPainter.ToneInk(palette, green, HalfInk)).IsEqualTo(0x80000000U | (GreenColour & 0x00FFFFFFU));
        await Assert.That(IconPainter.ToneInk(palette, plain, Ink)).IsEqualTo(Ink);
        await Assert.That(IconPainter.ToneInk(palette, unknown, Ink)).IsEqualTo(Ink);
        await Assert.That(IconPainter.ToneInk(SoftPalettes.Light, green, Ink)).IsEqualTo(Ink);
        await Assert.That(IconPainter.ToneInk(palette, green, palette.Window.InactiveForeground)).IsEqualTo(palette.Window.InactiveForeground);
        await Assert.That(IconPainter.ToneInk(palette, green, palette.Button.InactiveForeground)).IsEqualTo(palette.Button.InactiveForeground);
        await Assert.That(() => IconPainter.ToneInk(null!, green, Ink)).Throws<ArgumentNullException>();
        await Assert.That(() => IconPainter.ToneInk(palette, null!, Ink)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that drawing a toned mask icon puts the tone's colour in the square.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Draw_ATonedIcon_IsInTheTonesColour()
    {
        using var frame = new CpuFrame(Side, Side);
        var look = TestLook.For(frame.Shapes) with { Palette = SoftPalettes.Light with { Tones = Custom } };
        using (var pass = frame.Backend.BeginFrame())
        {
            _ = IconPainter.Draw(pass, look, Toned(Green), new(0, 0, BakedSamples.Medium, BakedSamples.Medium), Ink);
        }

        await Assert.That(frame.Pixel(Middle, Middle)).IsEqualTo(GreenColour);
    }

    /// <summary>Verifies that a disabled control's icon takes the colour of its text, so a button that cannot be pressed never looks ready.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Draw_ATonedIconOfADisabledControl_IsInTheTextColour()
    {
        using var frame = new CpuFrame(Side, Side);
        var look = TestLook.For(frame.Shapes) with { Palette = SoftPalettes.Light with { Tones = Custom } };
        using (var pass = frame.Backend.BeginFrame())
        {
            _ = IconPainter.Draw(pass, look, Toned(Green), new(0, 0, BakedSamples.Medium, BakedSamples.Medium), Ink, ControlState.Disabled);
        }

        await Assert.That(frame.Pixel(Middle, Middle)).IsEqualTo(Ink);
    }

    /// <summary>Verifies that the tones of a baked screen reach the icons its set loads, and an icon past the end of the tones has none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IconSet_Open_GivesIconsTheirScreensTones()
    {
        using var set = new IconSet(BakeTarget.Vulkan);
        var screen = BakedBytes.Screen(
            "Screen",
            BakeTarget.Vulkan,
            [new("first", BakedSamples.SquareMask(BakeTarget.Vulkan)), new("second", BakedSamples.RedPicture(BakeTarget.Vulkan))]) with
        {
            Tones = [Red],
        };
        using var lease = set.Open(screen);
        _ = set.TryGet("first", out var first);
        _ = set.TryGet("second", out var second);

        await Assert.That(first!.Tone).IsEqualTo(Red);
        await Assert.That(second!.Tone).IsEmpty();
    }

    /// <summary>Opens a mask icon of a tone.</summary>
    /// <param name="tone">The tone.</param>
    /// <returns>The icon.</returns>
    private static IconImage Toned(string tone) => IconImage.Open("toned", BakeTarget.Vulkan, static _ => BakedSamples.SquareMask(BakeTarget.Vulkan), 0, tone);
}
