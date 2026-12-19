// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text.Fonts;

/// <summary>Does the sums of a Type 2 glyph program.</summary>
internal static class Type2Arithmetic
{
    /// <summary>The add operator.</summary>
    private const int OpAdd = 10;

    /// <summary>The sub operator.</summary>
    private const int OpSub = 11;

    /// <summary>The mul operator.</summary>
    private const int OpMul = 24;

    /// <summary>The largest difference eq treats as equal: half the step of a 16.16 fixed-point number.</summary>
    private const float EqualTolerance = 1F / 131_072F;

    /// <summary>Computes add, sub, mul or div.</summary>
    /// <param name="op">The operator.</param>
    /// <param name="a">The first operand.</param>
    /// <param name="b">The second operand.</param>
    /// <returns>The result; division by zero gives zero.</returns>
    internal static float Calculate(int op, float a, float b) => op switch
    {
        OpAdd => a + b,
        OpSub => a - b,
        OpMul => a * b,
        _ => b is 0F ? 0F : a / b,
    };

    /// <summary>Computes the logical operators and eq, which give one for true and zero for false.</summary>
    /// <param name="op">The operator.</param>
    /// <param name="a">The first operand.</param>
    /// <param name="b">The second operand.</param>
    /// <returns>The result.</returns>
    internal static float CompareValues(int op, float a, float b)
    {
        var truth = op switch
        {
            Type2Interpreter.OpAnd => a is not 0F && b is not 0F,
            Type2Interpreter.OpOr => a is not 0F || b is not 0F,
            _ => MathF.Abs(a - b) <= EqualTolerance,
        };

        return truth ? 1F : 0F;
    }
}
