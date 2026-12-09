// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Builds a generator of edge-heavy values for each property type the public API exposes.</summary>
internal static class PropertyValues
{
    /// <summary>The longest list generated for a list property.</summary>
    private const int ListLength = 6;

    /// <summary>The largest side of a generated picture.</summary>
    private const int PictureSide = 6;

    /// <summary>The largest ordinary number generated for a size or position.</summary>
    private const int Ordinary = 2_000;

    /// <summary>The lowest ordinary number generated, a little below zero.</summary>
    private const int Low = -50;

    /// <summary>The largest index-like number generated.</summary>
    private const int IndexLimit = 400;

    /// <summary>A negative index further below the usual "none" marker.</summary>
    private const int FarNegative = -2;

    /// <summary>The longest generated time span, in milliseconds.</summary>
    private const int Milliseconds = 100_000;

    /// <summary>The last minute of a day.</summary>
    private const int LastMinute = (24 * 60) - 1;

    /// <summary>Gets edge doubles, including the values arithmetic gets wrong.</summary>
    internal static Gen<double> Double { get; } = Gen.Frequency(
        (FuzzInputs.Common, Gen.Double[Low, Ordinary]),
        (FuzzInputs.Rare, Gen.OneOf(double.NaN, double.PositiveInfinity, double.NegativeInfinity, 0D, -1D, double.MaxValue, double.MinValue, double.Epsilon)));

    /// <summary>Gets edge integers, including the extremes and negative indexes.</summary>
    internal static Gen<int> Int { get; } = Gen.Frequency(
        (FuzzInputs.Common, Gen.Int[-1, IndexLimit]),
        (FuzzInputs.Rare, Gen.OneOf(int.MinValue, int.MaxValue, FarNegative, 0)));

    /// <summary>Gets dates across the calendar, including its ends.</summary>
    private static Gen<DateOnly> Date { get; } = Gen.Frequency(
        (FuzzInputs.Common, Gen.Int[0, DateOnly.MaxValue.DayNumber].Select(DateOnly.FromDayNumber)),
        (FuzzInputs.Rare, Gen.OneOf(DateOnly.MinValue, DateOnly.MaxValue)));

    /// <summary>Gets tree nodes with a few children, so expanding and selecting reach real branches.</summary>
    private static Gen<TreeNode> Node { get; } = Gen.Select(Gen.String, Gen.String.Array[0, ListLength >> 1], static (text, children) =>
        new TreeNode(text, [.. children.Select(static child => new TreeNode(child))]));

    /// <summary>Gets small pictures, some of them missing pixels.</summary>
    private static Gen<ImagePixels> Picture { get; } = Gen.Select(Gen.Int[-1, PictureSide], Gen.Int[-1, PictureSide], Gen.Bool, static (width, height, complete) =>
    {
        var length = complete ? Math.Max(0, width * height * sizeof(uint)) : sizeof(uint);
        return new ImagePixels(width, height, new byte[length]);
    });

    /// <summary>Gets the generator for a property type, or <see langword="null"/> when the type cannot be generated.</summary>
    /// <param name="type">The property type.</param>
    /// <returns>The generator.</returns>
    internal static Gen<object?>? For(Type type)
    {
        if (type.IsEnum)
        {
            var values = Enum.GetValuesAsUnderlyingType(type);
            var count = values.Length;
            return Gen.Int[-1, count + 1].Select(index => (object?)Enum.ToObject(type, index >= 0 && index < count ? values.GetValue(index)! : index + IndexLimit));
        }

        return type switch
        {
            _ when type == typeof(bool) => Box(Gen.Bool),
            _ when type == typeof(double) => Box(Double),
            _ when type == typeof(float) => Box(Double.Select(static value => (float)value)),
            _ when type == typeof(int) => Box(Int),
            _ when type == typeof(long) => Box(Int.Select(static value => (long)value)),
            _ when type == typeof(short) => Box(Int.Select(static value => (short)Math.Clamp(value, short.MinValue, short.MaxValue))),
            _ when type == typeof(uint) => Box(Gen.UInt),
            _ when type == typeof(uint?) => Box(Gen.UInt.Nullable()),
            _ when type == typeof(string) => Box(FuzzInputs.Text),
            _ when type == typeof(TimeSpan) => Box(Gen.Int[-Milliseconds, Milliseconds].Select(static value => TimeSpan.FromMilliseconds(value))),
            _ when type == typeof(DateOnly) => Box(Date),
            _ when type == typeof(DateOnly?) => Box(Date.Nullable()),
            _ when type == typeof(TimeOnly?) => Box(Gen.Int[0, LastMinute].Select(static minutes => TimeOnly.FromTimeSpan(TimeSpan.FromMinutes(minutes))).Nullable()),
            _ when type == typeof(Key) => Box(FuzzInputs.Key),
            _ when type == typeof(KeyModifiers) => Box(FuzzInputs.Modifiers),
            _ when type == typeof(Conventions.InputConventions) => Box(FuzzInputs.Conventions),
            _ when type == typeof(LayoutRect) => Box(Gen.Select(Double, Double, Double, Double, static (x, y, width, height) => new LayoutRect(x, y, width, height))),
            _ when type == typeof(ImagePixels) => OrNull(Picture),
            _ when type == typeof(ReadOnlyMemory<byte>) => Box(Gen.Byte.Array[0, IndexLimit].Select(static bytes => new ReadOnlyMemory<byte>(bytes))),
            _ when type == typeof(IReadOnlyList<string>) => OrNull(FuzzInputs.Text.Select(static text => text ?? string.Empty).Array[0, ListLength]),
            _ when type == typeof(IReadOnlyList<int>) => OrNull(Int.Array[0, ListLength]),
            _ when type == typeof(IReadOnlyList<uint>) => OrNull(Gen.UInt.Array[0, ListLength]),
            _ when type == typeof(IReadOnlySet<int>) => OrNull(Int.Array[0, ListLength].Select(static values => new HashSet<int>(values))),
            _ when type == typeof(IReadOnlyList<IReadOnlyList<string>>) => OrNull(Gen.String.Array[0, ListLength].Select(static row => (IReadOnlyList<string>)row).Array[0, ListLength]),
            _ when type == typeof(IReadOnlyList<TreeNode>) => OrNull(Node.Array[0, ListLength]),
            _ when type == typeof(TreeNode) => OrNull(Node),
            _ when type == typeof(Sheets.SheetTone) => OrNull(Gen.Select(Gen.UInt, Gen.UInt, static (paper, ink) => new Sheets.SheetTone(paper, ink))),
            _ when type == typeof(Core.Accessibility.IAccessibleTree) => OrNull(Gen.Const(0).Select(static _ => new RecordingAccessibleCanvas())),
            _ => null,
        };
    }

    /// <summary>Boxes a generator's values.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="values">The values.</param>
    /// <returns>The boxed generator.</returns>
    private static Gen<object?> Box<T>(Gen<T> values) => values.Select(static value => (object?)value);

    /// <summary>Boxes a generator's values and sometimes yields null instead.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="values">The values.</param>
    /// <returns>The generator.</returns>
    private static Gen<object?> OrNull<T>(Gen<T> values) => Gen.Frequency((FuzzInputs.Common, Box(values)), (FuzzInputs.Rare, Gen.Const((object?)null)));
}
