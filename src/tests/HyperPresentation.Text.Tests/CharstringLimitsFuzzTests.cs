// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks the Type 2 limits are the numbers the format sets, and that a charstring that nests or stacks past them is refused, not run.</summary>
public sealed class CharstringLimitsFuzzTests
{
    /// <summary>The stack depth the Type 2 format sets.</summary>
    private const int StackDepth = 48;

    /// <summary>The size of the transient array the Type 2 format sets.</summary>
    private const int TransientSize = 32;

    /// <summary>The deepest subroutine call the Type 2 format sets.</summary>
    private const int MaxSubrDepth = 10;

    /// <summary>The byte that pushes the number one.</summary>
    private const byte OperandOne = 140;

    /// <summary>The byte of the end of a charstring.</summary>
    private const byte EndChar = 14;

    /// <summary>The most operands a test pushes.</summary>
    private const int MostOperands = 80;

    /// <summary>Verifies the limits hold the numbers of the format, and the scratch space holds the stack and the transient array.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Limits_HoldTheNumbersOfTheFormat()
    {
        using (Assert.Multiple())
        {
            await Assert.That(CharstringLimits.StackDepth).IsEqualTo(StackDepth);
            await Assert.That(CharstringLimits.TransientSize).IsEqualTo(TransientSize);
            await Assert.That(CharstringLimits.ScratchSize).IsEqualTo(StackDepth + TransientSize);
            await Assert.That(CharstringLimits.MaxSubrDepth).IsEqualTo(MaxSubrDepth);
        }
    }

    /// <summary>Verifies a charstring that pushes any number of operands, past what the stack holds too, then ends draws nothing and gives a finite width.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNumberOfOperands_DrawsNothing()
    {
        var cases = new CaseCount();
        Gen.Int[0, MostOperands].Sample(
            count =>
            {
                _ = cases.Add();
                var charstring = new byte[count + 1];
                Array.Fill(charstring, OperandOne, 0, count);
                charstring[count] = EndChar;
                Span<float> scratch = stackalloc float[CharstringLimits.ScratchSize];
                var sink = new RecordingOutlineSink();
                var interpreter = new Type2Interpreter([], default, new CffPrivate(default, 0, 0), false, scratch);
                interpreter.Run(charstring, 0, 0, ref sink);
                return sink.Events.Count == 0 && float.IsFinite(interpreter.Outcome.Width);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies any bytes run as a charstring, calls to missing subroutines and endless nesting included, without a failure and with a finite width.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyBytes_RunWithoutAFailure()
    {
        var cases = new CaseCount();
        Gen.Byte.Array[0, FuzzValues.ListLength].Sample(
            charstring =>
            {
                _ = cases.Add();
                Span<float> scratch = stackalloc float[CharstringLimits.ScratchSize];
                var sink = new RecordingOutlineSink();
                var interpreter = new Type2Interpreter(charstring, default, new CffPrivate(default, 0, 0), false, scratch);
                interpreter.Run(charstring, 0, 0, ref sink);
                return float.IsFinite(interpreter.Outcome.Width);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
