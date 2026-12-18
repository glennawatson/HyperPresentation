// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives font matrices whole-number entries, so every product is exact and a plain comparison is a fair one.</summary>
public sealed class FontMatrixFuzzTests
{
    /// <summary>The largest entry or coordinate.</summary>
    private const int Largest = 64;

    /// <summary>The scale of the default matrix: a thousandth.</summary>
    private const float Thousandth = 0.001F;

    /// <summary>Gets whole-number entries.</summary>
    private static Gen<float> Entry { get; } = Gen.Int[-Largest, Largest].Select(static value => (float)value);

    /// <summary>Gets matrices of whole-number entries.</summary>
    private static Gen<FontMatrix> Matrices { get; } = Gen.Select(Entry, Entry, Entry, Entry, Entry, Entry, static (a, b, c, d, e, f) => new FontMatrix(a, b, c, d, e, f));

    /// <summary>Verifies a product of two matrices moves a point as the second does and then the first does.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTwoMatrices_MultiplyAsTheirMovesInTurn()
    {
        var cases = new CaseCount();
        Gen.Select(Matrices, Matrices, Entry, Entry).Sample(
            (outer, inner, x, y) =>
            {
                _ = cases.Add();
                var product = outer.Multiply(inner);
                return FuzzFloats.Near(product.TransformX(x, y), outer.TransformX(inner.TransformX(x, y), inner.TransformY(x, y)))
                    && FuzzFloats.Near(product.TransformY(x, y), outer.TransformY(inner.TransformX(x, y), inner.TransformY(x, y)));
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the identity matrix leaves a matrix and a point as they are, from either side.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyMatrix_IsLeftAloneByTheIdentity()
    {
        var cases = new CaseCount();
        Gen.Select(Matrices, Entry, Entry).Sample(
            (matrix, x, y) =>
            {
                _ = cases.Add();
                return matrix.Multiply(FontMatrix.Identity) == matrix
                    && FontMatrix.Identity.Multiply(matrix) == matrix
                    && FuzzFloats.Near(FontMatrix.Identity.TransformX(x, y), x)
                    && FuzzFloats.Near(FontMatrix.Identity.TransformY(x, y), y);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a scale matrix scales both axes and nothing else, and the default matrix scales by a thousandth.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyScale_ScalesBothAxes()
    {
        var cases = new CaseCount();
        Gen.Select(Entry, Entry, Entry).Sample(
            (scale, x, y) =>
            {
                _ = cases.Add();
                var matrix = FontMatrix.FromScale(scale);
                return FuzzFloats.Near(matrix.TransformX(x, y), scale * x)
                    && FuzzFloats.Near(matrix.TransformY(x, y), scale * y)
                    && matrix == new FontMatrix(scale, 0, 0, scale, 0, 0)
                    && FontMatrix.Default == FontMatrix.FromScale(Thousandth)
                    && FuzzFloats.Near(FontMatrix.Default.TransformX(x, y), Thousandth * x);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies matrices that hold the same numbers are equal and hash alike, and one that differs in any number is not equal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyMatrix_IsComparedByItsSixNumbers()
    {
        var cases = new CaseCount();
        Matrices.Sample(
            matrix =>
            {
                _ = cases.Add();
                var copy = new FontMatrix(matrix.A, matrix.B, matrix.C, matrix.D, matrix.E, matrix.F);
                return matrix == copy
                    && matrix.GetHashCode() == copy.GetHashCode()
                    && matrix != matrix with { A = matrix.A + 1 }
                    && matrix != matrix with { F = matrix.F + 1 };
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
