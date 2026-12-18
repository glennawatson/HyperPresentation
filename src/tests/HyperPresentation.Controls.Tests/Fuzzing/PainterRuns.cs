// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Draws a painter's call on new frames and generates the places and states painters are fuzzed with.</summary>
internal static class PainterRuns
{
    /// <summary>The side of the frame painters draw into.</summary>
    internal const int Side = 160;

    /// <summary>The farthest a box starts from the frame's corner.</summary>
    private const double FarthestStart = 60;

    /// <summary>The widest or tallest a box is.</summary>
    private const double Widest = 80;

    /// <summary>Gets a box inside the frame, in whole and half pixels, that may have no room.</summary>
    internal static Gen<LayoutRect> Boxes { get; } = Gen.Select(
        Gen.Double[0, FarthestStart],
        Gen.Double[0, FarthestStart],
        Gen.Double[0, Widest],
        Gen.Double[0, Widest],
        static (x, y, width, height) => new LayoutRect(x, y, width, height));

    /// <summary>Gets any combination of a control's states.</summary>
    internal static Gen<ControlState> States { get; } = Gen.Int.Select(static bits => (ControlState)(bits & AllStates()));

    /// <summary>Gets a short text, sometimes empty.</summary>
    internal static Gen<string> Words { get; } = Gen.String[0, 10];

    /// <summary>Draws a call on a new frame and gives the frame's pixels.</summary>
    /// <param name="draw">The call.</param>
    /// <returns>The pixels.</returns>
    internal static byte[] Pixels(Action<IFramePass, ControlLook> draw)
    {
        using var frame = new CpuFrame(Side, Side);
        var look = TestLook.For(frame.Shapes);
        using (var pass = frame.Backend.BeginFrame())
        {
            draw(pass, look);
        }

        return [.. frame.Backend.FramePixels];
    }

    /// <summary>Draws a call twice and tells whether it drew the same pixels both times.</summary>
    /// <param name="draw">The call.</param>
    /// <returns>Whether the pixels are the same.</returns>
    internal static bool Repeats(Action<IFramePass, ControlLook> draw) => Pixels(draw).AsSpan().SequenceEqual(Pixels(draw));

    /// <summary>Tells whether two numbers are the same, a not-a-number matching another.</summary>
    /// <param name="first">The first number.</param>
    /// <param name="second">The second number.</param>
    /// <returns>Whether the numbers have the same bits.</returns>
    internal static bool Same(double first, double second) => BitConverter.DoubleToInt64Bits(first) == BitConverter.DoubleToInt64Bits(second);

    /// <summary>Gives the bits of every state.</summary>
    /// <returns>The bits.</returns>
    private static int AllStates()
    {
        var all = 0;
        foreach (var state in Enum.GetValues<ControlState>())
        {
            all |= (int)state;
        }

        return all;
    }
}
