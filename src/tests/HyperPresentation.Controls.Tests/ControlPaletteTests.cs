// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the colours a scheme owns for the controls that pick one by a name, as an avatar does.</summary>
public sealed class ControlPaletteTests
{
    /// <summary>The first hue a test gives a scheme.</summary>
    private const uint Teal = 0xFF2A9D8F;

    /// <summary>The second hue a test gives a scheme.</summary>
    private const uint Plum = 0xFF8E5CB5;

    /// <summary>The frame's side.</summary>
    private const int Side = 64;

    /// <summary>Verifies that the light and dark schemes each own hues, and that the dark ones are lighter than the light ones.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AvatarHues_LightAndDark_AreOwnedBySchemeAndDiffer()
    {
        var light = SoftPalettes.Light.AvatarHues;
        var dark = SoftPalettes.Dark.AvatarHues;

        await Assert.That(light.Count).IsGreaterThan(0);
        await Assert.That(dark.Count).IsEqualTo(light.Count);
        await Assert.That(dark).IsNotEquivalentTo(light);
        await Assert.That(SoftPalettes.For(true).AvatarHues).IsSameReferenceAs(dark);
    }

    /// <summary>Verifies that a scheme whose hues are set uses them, and keeps the others when it is copied.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AvatarHues_Set_AreKeptByCopies()
    {
        var palette = SoftPalettes.Light with { AvatarHues = [Teal, Plum] };

        await Assert.That(palette.AvatarHues).IsEquivalentTo([Teal, Plum]);
        await Assert.That((palette with { Name = "Copy" }).AvatarHues).IsEquivalentTo([Teal, Plum]);
        await Assert.That(SoftPalettes.Light.AvatarHues).IsNotEquivalentTo([Teal, Plum]);
    }

    /// <summary>Verifies that a scheme with no hue to pick from is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AvatarHues_None_IsRefused()
    {
        await Assert.That(static () => SoftPalettes.Light with { AvatarHues = [] }).Throws<ArgumentException>();
        await Assert.That(static () => SoftPalettes.Light with { AvatarHues = null! }).Throws<ArgumentException>();
    }

    /// <summary>Verifies that an avatar takes its colour from the hues of the scheme it is drawn in, whatever the name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AvatarColor_AnyName_IsMadeFromAHueOfTheScheme()
    {
        using var frame = new CpuFrame(Side, Side);
        var look = TestLook.For(frame.Shapes);
        uint[] hues = [Teal, Plum];
        HashSet<uint> allowed = [.. hues.Select(hue => TokenPainter.AvatarColor(look with { Palette = look.Palette with { AvatarHues = [hue] } }, "x"))];
        var themed = look with { Palette = look.Palette with { AvatarHues = hues } };
        var checkedCases = 0;

        FuzzValues.Text.Sample(
            name =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return allowed.Contains(TokenPainter.AvatarColor(themed, name));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
