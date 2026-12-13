// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Conventions;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>
/// The values of the types only this library's members take, such as dates, keys and pictures, for the test generator: an edge-heavy
/// generator of each, and the edge values of each that a sweep puts every member through. The last edge of each type is its most
/// typical value, so a sweep leaves each member usable for the members swept after it.
/// </summary>
internal static class PropertyValues
{
    /// <summary>The longest list generated for a list property.</summary>
    private const int ListLength = FuzzValues.ListLength;

    /// <summary>The largest side of a generated picture.</summary>
    private const int PictureSide = 6;

    /// <summary>The largest ordinary number used in a typical time.</summary>
    private const int Ordinary = 2_000;

    /// <summary>The largest index-like number generated.</summary>
    private const int IndexLimit = FuzzValues.IndexLimit;

    /// <summary>The last minute of a day.</summary>
    private const int LastMinute = (24 * 60) - 1;

    /// <summary>The right-to-left override control character, named so the source holds no hidden bidirectional character.</summary>
    private const char RightToLeftOverride = '\x202E';

    /// <summary>A typical size or position, used as the last edge so a swept member stays usable.</summary>
    private const double Typical = 120;

    /// <summary>The year of the typical date.</summary>
    private const int TypicalYear = 2026;

    /// <summary>Gets edge doubles, including the values arithmetic gets wrong.</summary>
    internal static Gen<double> Double => FuzzValues.Double;

    /// <summary>Gets edge integers, including the extremes and negative indexes.</summary>
    internal static Gen<int> Int => FuzzValues.Int;

    /// <summary>Gets any minute of the day.</summary>
    internal static Gen<TimeOnly> Times { get; } = Gen.Int[0, LastMinute].Select(static minutes => TimeOnly.FromTimeSpan(TimeSpan.FromMinutes(minutes)));

    /// <summary>Gets dates across the calendar, including its ends.</summary>
    internal static Gen<DateOnly> Dates { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Int[0, DateOnly.MaxValue.DayNumber].Select(DateOnly.FromDayNumber)),
        (FuzzCounts.Rare, Gen.OneOf(DateOnly.MinValue, DateOnly.MaxValue)));

    /// <summary>Gets sizes of any width and height.</summary>
    internal static Gen<ControlSize> Sizes { get; } = Gen.Select(Double, Double, static (width, height) => new ControlSize(width, height));

    /// <summary>Gets rectangles of any place and size.</summary>
    internal static Gen<LayoutRect> Rects { get; } = Gen.Select(Double, Double, Double, Double, static (x, y, width, height) => new LayoutRect(x, y, width, height));

    /// <summary>Gets small pictures, some of them missing pixels, or null.</summary>
    internal static Gen<ImagePixels?> Pictures { get; } = FuzzValues.OrNull(Gen.Select(Gen.Int[-1, PictureSide], Gen.Int[-1, PictureSide], Gen.Bool, static (width, height, complete) =>
    {
        var length = complete ? Math.Max(0, width * height * sizeof(uint)) : sizeof(uint);
        return new ImagePixels(width, height, new byte[length]);
    }));

    /// <summary>Gets tree nodes with a few children, so expanding and selecting reach real branches, or null.</summary>
    internal static Gen<TreeNode?> Nodes { get; } = FuzzValues.OrNull(Node());

    /// <summary>Gets lists of tree nodes, or null.</summary>
    internal static Gen<IReadOnlyList<TreeNode>?> NodeLists { get; } = FuzzValues.OrNull(Node().Array[0, ListLength].Select(static nodes => (IReadOnlyList<TreeNode>)nodes));

    /// <summary>Gets rows of text, or null.</summary>
    internal static Gen<IReadOnlyList<IReadOnlyList<string>>?> Rows { get; } =
        FuzzValues.OrNull(Gen.String.Array[0, ListLength].Select(static row => (IReadOnlyList<string>)row).Array[0, ListLength].Select(static rows => (IReadOnlyList<IReadOnlyList<string>>)rows));

    /// <summary>Gets lists of properties of every kind, some with choices, some read-only, or null.</summary>
    internal static Gen<IReadOnlyList<PropertyItem>?> PropertyLists { get; } =
        FuzzValues.OrNull(Property().Array[0, ListLength].Select(static items => (IReadOnlyList<PropertyItem>)items));

    /// <summary>Gets paper and ink colours, or null.</summary>
    internal static Gen<SheetTone?> Tones { get; } = FuzzValues.OrNull(Gen.Select(Gen.UInt, Gen.UInt, static (paper, ink) => new SheetTone(paper, ink)));

    /// <summary>Gets points on and off sheets, with any coordinates.</summary>
    internal static Gen<SheetPoint> SheetPoints { get; } = Gen.Select(Gen.Int[-1, ListLength], Double, Double, static (sheet, x, y) => new SheetPoint(sheet, x, y));

    /// <summary>Gets areas on sheets that may not exist, with any size.</summary>
    internal static Gen<SheetArea> SheetAreas { get; } = Gen.Select(Gen.Int[-1, ListLength], Rects, static (sheet, area) => new SheetArea(sheet, area.X, area.Y, area.Width, area.Height));

    /// <summary>Gets spans between any two points, finished or not.</summary>
    internal static Gen<SheetSpan> SheetSpans { get; } = Gen.Select(SheetPoints, SheetPoints, Gen.Bool, static (start, end, finished) => new SheetSpan(start, end, finished));

    /// <summary>Gets marks of every kind, on sheets that may not exist, with any size, or null.</summary>
    internal static Gen<SheetMark[]?> Marks { get; } = FuzzValues.OrNull(
        Gen.Select(Gen.Int[-1, ListLength], Rects, Gen.Enum<SheetMarkKind>(), static (sheet, area, kind) => new SheetMark(sheet, area.X, area.Y, area.Width, area.Height, kind))
            .Array[0, ListLength]);

    /// <summary>Gets a fresh accessibility tree, or null.</summary>
    internal static Gen<IAccessibleTree?> AccessibleTrees { get; } = FuzzValues.OrNull(Gen.Const<IAccessibleTree>(static () => new RecordingAccessibleCanvas()));

    /// <summary>Gets a painted icon, or null.</summary>
    internal static Gen<IToolIcon?> Icons { get; } = FuzzValues.OrNull(Gen.Const<IToolIcon>(static () => new PaintedIcon()));

    /// <summary>Gets fresh menus of a few items, as each element owns its context menu and disposes it, or null.</summary>
    internal static Gen<Menu?> Menus { get; } = FuzzValues.OrNull(Gen.Int[0, ListLength].Select(MenuOf));

    /// <summary>Gets key chords of any key and modifiers.</summary>
    internal static Gen<KeyChord> Chords { get; } = Gen.Select(FuzzInputs.Key, FuzzInputs.Modifiers, static (key, held) => new KeyChord(key, held));

    /// <summary>Gets fresh sections outside any accordion, or null.</summary>
    internal static Gen<Expander?> Expanders { get; } = FuzzValues.OrNull(Gen.Const(static () => new Expander()));

    /// <summary>Gets fresh radio buttons outside any group, or null.</summary>
    internal static Gen<RadioButton?> RadioButtons { get; } = FuzzValues.OrNull(Gen.Const(static () => new RadioButton()));

    /// <summary>Gets edits of any property name and value.</summary>
    internal static Gen<PropertyEdit> PropertyEdits { get; } = Gen.Select(Gen.String, Gen.String, static (name, value) => new PropertyEdit(name, value));

    /// <summary>Gets the flags' edges.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static bool[] Flags() => [false, true];

    /// <summary>Gets the doubles' edges: the values arithmetic gets wrong, then a typical size.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static double[] Doubles() => [double.NaN, double.NegativeInfinity, double.PositiveInfinity, -1D, 0D, double.MaxValue, Typical];

    /// <summary>Gets the single precision numbers' edges.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static float[] Floats() => [float.NaN, float.NegativeInfinity, float.PositiveInfinity, -1F, 0F, float.MaxValue, (float)Typical];

    /// <summary>Gets the integers' edges.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static int[] Ints() => [int.MinValue, -1, int.MaxValue, IndexLimit, 0, 1];

    /// <summary>Gets the long integers' edges.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static long[] Longs() => [long.MinValue, -1L, long.MaxValue, 0L, 1L];

    /// <summary>Gets the short integers' edges.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static short[] Shorts() => [short.MinValue, -1, short.MaxValue, 0, 1];

    /// <summary>Gets the colours' edges.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static uint[] Colors() => [0U, uint.MaxValue, 1U];

    /// <summary>Gets the optional colours' edges.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static uint?[] OptionalColors() => [null, 0U, uint.MaxValue];

    /// <summary>Gets the texts' edges.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static string?[] Texts() => [null, string.Empty, " ", $"{RightToLeftOverride}\U0001F600", new('x', IndexLimit), "text"];

    /// <summary>Gets the time spans' edges.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static TimeSpan[] Spans() => [TimeSpan.MinValue, TimeSpan.Zero, TimeSpan.FromMilliseconds(-1), TimeSpan.MaxValue, TimeSpan.FromSeconds(1)];

    /// <summary>Gets the dates' edges.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static DateOnly[] DateEdges() => [DateOnly.MinValue, DateOnly.MaxValue, Today()];

    /// <summary>Gets the optional dates' edges.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static DateOnly?[] OptionalDates() => [null, DateOnly.MinValue, DateOnly.MaxValue, Today()];

    /// <summary>Gets the times' edges.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static TimeOnly[] TimeEdges() => [TimeOnly.MinValue, TimeOnly.MaxValue, TypicalTime()];

    /// <summary>Gets the optional times' edges.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static TimeOnly?[] OptionalTimes() => [null, TimeOnly.MinValue, TimeOnly.MaxValue, TypicalTime()];

    /// <summary>Gets the sizes' edges.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static ControlSize[] SizeEdges() => [new(double.NaN, double.PositiveInfinity), new(-1, -1), default, new(Typical, Ordinary)];

    /// <summary>Gets the modifiers' edges: every bit, none, all four, then one.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static KeyModifiers[] ModifierEdges() =>
        [(KeyModifiers)(-1), KeyModifiers.None, KeyModifiers.Control | KeyModifiers.Shift | KeyModifiers.Alt | KeyModifiers.Meta, KeyModifiers.Control];

    /// <summary>Gets the conventions' edges.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static InputConventions[] ConventionEdges() => [default, InputConventions.MacOS, InputConventions.Gnome];

    /// <summary>Gets the rectangles' edges.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static LayoutRect[] RectEdges() => [new(double.NaN, double.NaN, double.NaN, double.NaN), new(-1, -1, -1, -1), default, new(0, 0, Typical, Typical)];

    /// <summary>Gets the pictures' edges.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static ImagePixels?[] PictureEdges() =>
        [null, new(0, 0, Array.Empty<byte>()), new(PictureSide, PictureSide, new byte[sizeof(uint)]), new(1, 1, new byte[sizeof(uint)])];

    /// <summary>Gets the byte memories' edges.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static ReadOnlyMemory<byte>[] ByteEdges() => [ReadOnlyMemory<byte>.Empty, new ReadOnlyMemory<byte>(new byte[IndexLimit])];

    /// <summary>Gets the text lists' edges.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static IReadOnlyList<string>?[] TextListEdges() => [null, [], [string.Empty, "a", "b"]];

    /// <summary>Gets the integer lists' edges.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static IReadOnlyList<int>?[] IntListEdges() => [null, [], [-1, int.MaxValue], [0, 1]];

    /// <summary>Gets the colour lists' edges.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static IReadOnlyList<uint>?[] ColorListEdges() => [null, [], [0U, uint.MaxValue]];

    /// <summary>Gets the integer sets' edges.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static IReadOnlySet<int>?[] IntSetEdges() => [null, new HashSet<int>(), new HashSet<int> { -1, int.MaxValue }, new HashSet<int> { 0 }];

    /// <summary>Gets the rows' edges.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static IReadOnlyList<IReadOnlyList<string>>?[] RowEdges() => [null, [], [[], ["a", "b", "c"]], [["a", "b"], ["c", "d"]]];

    /// <summary>Gets the tree node lists' edges.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static IReadOnlyList<TreeNode>?[] NodeListEdges() => [null, [], [new("a", [new("b")]), new("c")]];

    /// <summary>Gets the tree nodes' edges.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static TreeNode?[] NodeEdges() => [null, new(string.Empty)];

    /// <summary>Gets the property lists' edges.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static IReadOnlyList<PropertyItem>?[] PropertyListEdges() =>
        [null, [], [new("A", "n", PropertyKind.Choice, "x", ["x"], false), new(null!, "t", PropertyKind.Number, "1.5", null!, true)]];

    /// <summary>Gets the paper and ink colours' edges.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static SheetTone?[] ToneEdges() => [null, new(0, uint.MaxValue), SheetTone.None];

    /// <summary>Gets the accessibility trees' edges.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static IAccessibleTree?[] AccessibleTreeEdges() => [null, new RecordingAccessibleCanvas()];

    /// <summary>Gets the icons' edges.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static IToolIcon?[] IconEdges() => [null, new PaintedIcon()];

    /// <summary>Gets the menus' edges: none, then a fresh menu of one item.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static Menu?[] MenuEdges() => [null, MenuOf(1)];

    /// <summary>Gets the key chords' edges.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static KeyChord[] ChordEdges() => [default, new((Key)IndexLimit, (KeyModifiers)(-1)), new(Key.S, KeyModifiers.Control | KeyModifiers.Shift)];

    /// <summary>Gets the sections' edges: none, then a fresh section outside any accordion.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static Expander?[] ExpanderEdges() => [null, new Expander()];

    /// <summary>Gets the radio buttons' edges: none, then a fresh button outside any group.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static RadioButton?[] RadioButtonEdges() => [null, new RadioButton()];

    /// <summary>Gets the property edits' edges: the empty edit, then a typical one.</summary>
    /// <returns>The values.</returns>
    [EdgeValues]
    internal static PropertyEdit[] PropertyEditEdges() => [default, new(string.Empty, "text")];

    /// <summary>Gets a typical date: a fixed day, so sweeps replay the same way.</summary>
    /// <returns>The date.</returns>
    private static DateOnly Today() => new(TypicalYear, 1, 1);

    /// <summary>Gets a typical time of day.</summary>
    /// <returns>The time.</returns>
    private static TimeOnly TypicalTime() => TimeOnly.FromTimeSpan(TimeSpan.FromHours(Typical / Ordinary));

    /// <summary>Gets properties of every kind, some with choices, some read-only.</summary>
    /// <returns>The generator.</returns>
    private static Gen<PropertyItem> Property() => Gen.Select(
        Gen.String,
        Gen.String,
        Gen.Enum<PropertyKind>(),
        Gen.String,
        Gen.String.Array[0, ListLength >> 1],
        Gen.Bool,
        static (category, name, kind, value, choices, locked) => new PropertyItem(category, name, kind, value, choices, locked));

    /// <summary>Gets tree nodes with a few children.</summary>
    /// <returns>The generator.</returns>
    private static Gen<TreeNode> Node() => Gen.Select(Gen.String, Gen.String.Array[0, ListLength >> 1], static (text, children) =>
        new TreeNode(text, [.. children.Select(static child => new TreeNode(child))]));

    /// <summary>Makes a fresh menu of items, as each element owns its context menu and disposes it.</summary>
    /// <param name="count">The number of items.</param>
    /// <returns>The menu.</returns>
    private static Menu MenuOf(int count)
    {
        var menu = new Menu();
        for (var i = 0; i < count; i++)
        {
            menu.Add(new MenuItem { Text = "Item" });
        }

        return menu;
    }
}
