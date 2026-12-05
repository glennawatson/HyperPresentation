// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperUI.Text.Tests;

/// <summary>Checks that the bundled faces are read and measured as fonts.</summary>
public sealed class FontFaceTests
{
    /// <summary>The size the tests measure at, in pixels per em.</summary>
    private const float Size = 20;

    /// <summary>Verifies that every bundled family and style opens.</summary>
    /// <param name="family">The family.</param>
    /// <param name="bold">Whether bold.</param>
    /// <param name="italic">Whether italic.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(TextFamily.Sans, false, false)]
    [Arguments(TextFamily.Sans, true, true)]
    [Arguments(TextFamily.Serif, false, true)]
    [Arguments(TextFamily.Mono, true, false)]
    public async Task Bundled_Opens(TextFamily family, bool bold, bool italic)
    {
        var face = BundledFaces.Get(family, bold, italic);

        await Assert.That(face).IsNotNull();
        await Assert.That(face!.Has(new('A'))).IsTrue();
        await Assert.That(face.Ascent(Size)).IsGreaterThan(0);
        await Assert.That(face.Descent(Size)).IsGreaterThan(0);
    }

    /// <summary>Verifies that a longer text measures wider, and that a fixed-pitch face gives every letter the same width.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Measure_GrowsWithTheText()
    {
        var sans = BundledFaces.Get(TextFamily.Sans, false, false)!;
        var mono = BundledFaces.Get(TextFamily.Mono, false, false)!;

        await Assert.That(sans.Measure("Hello world", Size)).IsGreaterThan(sans.Measure("Hello", Size));
        await Assert.That(sans.Measure("iii", Size)).IsLessThan(sans.Measure("WWW", Size));
        await Assert.That(mono.Measure("iii", Size)).IsEqualTo(mono.Measure("WWW", Size));
    }

    /// <summary>Verifies that bytes that are not a font open as nothing rather than throwing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_NotAFont_IsNull()
    {
        var face = FontFace.Open("not a font file at all"u8.ToArray(), 0);

        await Assert.That(face).IsNull();
        await Assert.That(FontFace.FaceCount("ttcf"u8)).IsEqualTo(1);
    }
}
