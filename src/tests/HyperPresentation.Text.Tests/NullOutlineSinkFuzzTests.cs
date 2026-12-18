// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the sink that ignores outlines any command, through the interface and directly.</summary>
public sealed class NullOutlineSinkFuzzTests
{
    /// <summary>Verifies the sink takes any command through the interface and stays equal to every other such sink.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCommands_LeaveTheSinkEqualToANewOne()
    {
        var cases = new CaseCount();
        Gen.Select(FuzzValues.Float, FuzzValues.Float, FuzzValues.Float, FuzzValues.Float, FuzzValues.Float, FuzzValues.Float).Sample(
            (a, b, c, d, e, f) =>
            {
                _ = cases.Add();
                var sink = default(NullOutlineSink);
                Send(ref sink, a, b, c, d, e, f);
                return sink.Equals(default(NullOutlineSink)) && sink.GetHashCode() == default(NullOutlineSink).GetHashCode() && sink == default;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Drives a sink with one command of each kind, called through the sink interface.</summary>
    /// <typeparam name="TSink">The kind of sink that is driven.</typeparam>
    /// <param name="sink">The sink.</param>
    /// <param name="a">The across position of the first point.</param>
    /// <param name="b">The up position of the first point.</param>
    /// <param name="c">The across position of the second point.</param>
    /// <param name="d">The up position of the second point.</param>
    /// <param name="e">The across position of the third point.</param>
    /// <param name="f">The up position of the third point.</param>
    private static void Send<TSink>(ref TSink sink, float a, float b, float c, float d, float e, float f)
        where TSink : IGlyphOutlineSink
    {
        sink.MoveTo(a, b);
        sink.LineTo(c, d);
        sink.QuadraticTo(a, b, c, d);
        sink.CubicTo(a, b, c, d, e, f);
        sink.Close();
    }
}
