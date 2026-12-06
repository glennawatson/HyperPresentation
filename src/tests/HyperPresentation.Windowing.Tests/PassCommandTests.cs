// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Cpu;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks how two recorded draws are compared: bit for bit, so a frame is only left undrawn when nothing could differ.</summary>
public sealed class PassCommandTests
{
    /// <summary>The colour of the draws.</summary>
    private const uint Colour = 0xFF112233;

    /// <summary>The opacity of the draws.</summary>
    private const double Opacity = 0.5;

    /// <summary>The left edge of the draws' area.</summary>
    private const double Left = 1;

    /// <summary>The top edge of the draws' area.</summary>
    private const double Top = 2;

    /// <summary>The width of the draws' area.</summary>
    private const double Wide = 3;

    /// <summary>The height of the draws' area.</summary>
    private const double Tall = 4;

    /// <summary>A version of a picture other than the first.</summary>
    private const int NextVersion = 2;

    /// <summary>Verifies that equal draws have the same hash and differ when any one part differs.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Draws_AreEqualOnlyWhenEveryPartIs()
    {
        using var picture = new CpuPixelSurface(1, 1);
        var draw = new PassCommand(PassCommandKind.Fill, new(Left, Top, Wide, Tall), Colour, picture, 1, true, Opacity);
        PassCommand[] changed =
        [
            draw with { Kind = PassCommandKind.Clear },
            draw with { Argb = 0 },
            draw with { Version = NextVersion },
            draw with { Smooth = false },
            draw with { Surface = null },
            draw with { Area = new(0, Top, Wide, Tall) },
            draw with { Area = new(Left, 0, Wide, Tall) },
            draw with { Area = new(Left, Top, 0, Tall) },
            draw with { Area = new(Left, Top, Wide, 0) },
            draw with { Opacity = 1 },
        ];

        var same = draw with { };

        await Assert.That(draw.Equals(same)).IsTrue();
        await Assert.That(draw.GetHashCode()).IsEqualTo(same.GetHashCode());
        await Assert.That(Array.TrueForAll(changed, other => !draw.Equals(other))).IsTrue();
    }
}
