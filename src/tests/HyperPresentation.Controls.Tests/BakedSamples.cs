// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests;

/// <summary>Baked icons for the tests: a square mask, a picture of two colours, and the screens that hold them.</summary>
internal static class BakedSamples
{
    /// <summary>The side of the smallest baked size.</summary>
    internal const int Small = 16;

    /// <summary>The side of the middle baked size.</summary>
    internal const int Medium = 24;

    /// <summary>The side of the largest baked size.</summary>
    internal const int Large = 32;

    /// <summary>The share of a side that is left clear on each side of the square.</summary>
    private const int Margin = 4;

    /// <summary>Gets the end point the samples are baked for unless a test says another.</summary>
    internal static BakeTarget Target => BakeTarget.Vulkan;

    /// <summary>Gets the colours the tests draw masks in.</summary>
    internal static uint[] Colors { get; } = [0xFF0000FF, 0xFFFF0000, 0x80336699, 0xFF000000];

    /// <summary>Gets icons of masks and pictures, baked for any end point.</summary>
    internal static Gen<IconImage> Images { get; } = Gen.Select(Gen.Bool, Gen.Int[1, 3], Gen.Enum<BakeTarget>().Where(static target => target != BakeTarget.None), Image);

    /// <summary>Gets the sizes the samples are baked at.</summary>
    /// <returns>The sizes, smallest first.</returns>
    internal static int[] Sizes() => [Small, Medium, Large];

    /// <summary>Makes the baked bytes of a mask of a square that fills the middle half of each size.</summary>
    /// <param name="target">The end point.</param>
    /// <returns>The bytes.</returns>
    internal static byte[] SquareMask(BakeTarget target) => BakedBytes.Mask(target, Sizes(), static (size, x, y) => Inside(size, x, y) ? byte.MaxValue : (byte)0);

    /// <summary>Makes the baked bytes of a picture of a half opaque red square on nothing.</summary>
    /// <param name="target">The end point.</param>
    /// <returns>The bytes.</returns>
    internal static byte[] RedPicture(BakeTarget target) => BakedBytes.Bitmap(target, Sizes(), static (size, x, y) => Inside(size, x, y) ? 0x80800000U : 0U);

    /// <summary>Opens baked bytes as an icon.</summary>
    /// <param name="name">The name.</param>
    /// <param name="target">The end point.</param>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The icon.</returns>
    internal static IconImage Open(string name, BakeTarget target, byte[] bytes) => IconImage.Open(name, target, _ => bytes, 0);

    /// <summary>Makes an icon.</summary>
    /// <param name="mask">Whether it is a mask or a picture.</param>
    /// <param name="number">Which of the icons it is, for its name.</param>
    /// <param name="target">The end point.</param>
    /// <returns>The icon.</returns>
    internal static IconImage Image(bool mask, int number, BakeTarget target) =>
        Open($"sample{number}", target, mask ? SquareMask(target) : RedPicture(target));

    /// <summary>Tells whether a pixel is inside the square.</summary>
    /// <param name="size">The side.</param>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns><see langword="true"/> for the middle half.</returns>
    private static bool Inside(int size, int x, int y) => x >= size / Margin && x < size - (size / Margin) && y >= size / Margin && y < size - (size / Margin);
}
