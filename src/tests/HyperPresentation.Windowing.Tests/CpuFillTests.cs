// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using HyperPresentation.Rendering.Cpu;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks how one colour is written into pixels: replacing what is there, and blended over it.</summary>
public sealed class CpuFillTests
{
    /// <summary>The pixels in the spans the tests fill.</summary>
    private const int Pixels = 8;

    /// <summary>A colour that is half transparent red.</summary>
    private const uint HalfRed = 0x80FF0000;

    /// <summary>An opaque blue.</summary>
    private const uint Blue = 0xFF0000FF;

    /// <summary>The alpha of half transparent red, which premultiplying leaves.</summary>
    private const uint HalfAlpha = 0x80;

    /// <summary>Verifies that fill replaces every pixel with the colour, premultiplied.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Fill_ReplacesEveryPixelWithThePremultipliedColour()
    {
        var span = new byte[Pixels * sizeof(uint)];

        CpuFill.Fill(span, HalfRed);

        var pixels = MemoryMarshal.Cast<byte, uint>(span).ToArray();
        await Assert.That(pixels.Distinct().Count()).IsEqualTo(1);
        await Assert.That(pixels[0] >> 24).IsEqualTo(HalfAlpha);
        await Assert.That((pixels[0] >> 16) & 0xFF).IsEqualTo(HalfAlpha);
    }

    /// <summary>Verifies that an opaque colour replaces pixels and another is blended over them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Over_ReplacesWithOpaque_AndBlendsTheRest()
    {
        var replaced = new byte[Pixels * sizeof(uint)];
        var blended = new byte[Pixels * sizeof(uint)];
        CpuFill.Fill(blended, Blue);

        CpuFill.Over(replaced, Blue);
        CpuFill.Over(blended, HalfRed);

        await Assert.That(MemoryMarshal.Cast<byte, uint>(replaced)[0]).IsEqualTo(Blue);
        await Assert.That(MemoryMarshal.Cast<byte, uint>(blended)[0]).IsNotEqualTo(Blue);
    }
}
