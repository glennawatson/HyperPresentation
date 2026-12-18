// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Numerics;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks when an ink pad draws its strokes and when it makes its picture again.</summary>
public sealed class ElementInkDrawTests
{
    /// <summary>The width and height of the window.</summary>
    private const int Side = 200;

    /// <summary>A width and height an ink pad is asked for.</summary>
    private const double PadSide = 80;

    /// <summary>A different width an ink pad is then asked for.</summary>
    private const double WiderPad = 120;

    /// <summary>The far end of a stroke.</summary>
    private const float Far = 40;

    /// <summary>Verifies that a pad with no width or no height draws nothing and makes no picture.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Draw_PadWithNoWidthOrNoHeight_MakesNoPicture()
    {
        using var column = new Column();
        using var flat = new InkPad { Width = PadSide, Height = 0, Strokes = [Stroke()] };
        using var thin = new InkPad { Width = 0, Height = PadSide, Strokes = [Stroke()] };
        column.Add(flat);
        column.Add(thin);
        using var driver = new ElementDriver(column, Side, Side);

        driver.Paint();

        using (Assert.Multiple())
        {
            await Assert.That(flat.Surface).IsNull();
            await Assert.That(thin.Surface).IsNull();
        }
    }

    /// <summary>Verifies that a pad that changes size gets a new picture of its strokes, and lets the old one go.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Draw_PadThatChangesSize_MakesANewPicture()
    {
        using var column = new Column();
        using var pad = new InkPad { Width = PadSide, Height = PadSide, Strokes = [Stroke()] };
        column.Add(pad);
        using var driver = new ElementDriver(column, Side, Side);
        driver.Paint();
        var first = pad.Surface;

        pad.Width = WiderPad;
        driver.Paint();

        using (Assert.Multiple())
        {
            await Assert.That(first).IsNotNull();
            await Assert.That(pad.Surface).IsNotNull();
            await Assert.That(pad.Surface).IsNotSameReferenceAs(first);
        }
    }

    /// <summary>Makes a stroke across part of a pad.</summary>
    /// <returns>The stroke.</returns>
    private static InkStroke Stroke() => new([new Vector2(1, 1), new Vector2(Far, Far)]);
}
