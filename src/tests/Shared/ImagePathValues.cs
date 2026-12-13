// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Numerics;
using CsCheck;
using HyperCodecs.Imaging;

namespace HyperPresentation.Testing;

/// <summary>Paths for the members that draw or fill shapes, which the test generator cannot build itself as they come from HyperCodecs.</summary>
internal static class ImagePathValues
{
    /// <summary>How far outside a small surface a shape's corners may land.</summary>
    private const float Reach = 80F;

    /// <summary>Gets points around and outside a small surface, now and then not a number or infinite.</summary>
    private static readonly Gen<Vector2> Points = Gen.Select(Coordinates(), Coordinates(), static (x, y) => new Vector2(x, y));

    /// <summary>The ways a path is made.</summary>
    private static readonly Func<ImagePath, Vector2, Vector2, Vector2[], ImagePath>[] Shapes =
    [
        static (path, _, _, _) => path,
        static (path, corner, size, _) => path.AddRectangle(corner, size),
        static (path, corner, size, _) => path.AddEllipse(corner, size),
        static (path, _, _, polygon) => path.AddPolygon(polygon),
        static (path, start, end, _) => path.MoveTo(start).CubicTo(end, start + end, end - start),
    ];

    /// <summary>Gets paths: empty, or a rectangle, an ellipse, a polygon and an open curve between drawn points.</summary>
    internal static Gen<ImagePath> Paths { get; } =
        from shape in Gen.Int[0, Shapes.Length - 1]
        from corner in Points
        from size in Points
        from polygon in Points.Array[0, FuzzValues.ListLength]
        select Shapes[shape](new(), corner, size, polygon);

    /// <summary>Gets coordinates near a small surface, now and then any single precision value.</summary>
    /// <returns>The generator.</returns>
    private static Gen<float> Coordinates() => Gen.Frequency((FuzzCounts.Common, Gen.Float[-Reach, Reach]), (FuzzCounts.Rare, FuzzValues.Float));
}
