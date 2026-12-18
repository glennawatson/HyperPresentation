// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks how a type is named for the schema and how its lists, items and settable properties are found, from the type alone.</summary>
public sealed class LiteralShapesTests
{
    /// <summary>A class with a field of each type the shapes tell apart.</summary>
    private const string Source = """
        namespace Sample
        {

        public enum Mode { Plain, Wide }

        public sealed record Point(int X, int Y);

        public sealed class Bag
        {
            public string Name { get; set; } = "";
        }

        public struct Stats
        {
            public double Mean { get; set; }
            public double Spread { get; set; }
        }

        public sealed class Closed
        {
            private Closed() { }
            public int Size { get; set; }
        }

        public abstract class Template
        {
            public int Size { get; set; }
        }

        public sealed class Bare { }

        public struct Memory<T> { }

        public struct ReadOnlyMemory<TFirst, TSecond> { }

        public sealed class Holder
        {
            public string Text = "";
            public System.ReadOnlyMemory<byte> Bytes;
            public System.Memory<int> Wholes;
            public Memory<int> OwnMemory;
            public ReadOnlyMemory<int, int> Pair;
            public global::Other.System.Memory<int> NestedMemory;
            public bool Flag;
            public double Number;
            public float Single;
            public decimal Money;
            public int Whole;
            public long Long;
            public int Plain;
            public uint Hue;
            public System.Collections.Generic.IReadOnlyList<uint> Hues = null!;
            public Mode Mode;
            public Mode? MaybeMode;
            public int? MaybeWhole;
            public System.DateOnly Day;
            public System.TimeOnly Time;
            public Point Spot = null!;
            public Bag Bag = null!;
            public Stats Stats;
            public Closed Closed = null!;
            public Template Template = null!;
            public Bare Bare = null!;
            public object Any = null!;
            public System.Collections.Generic.Dictionary<string, int> Map = null!;
            public double[] Numbers = null!;
            public double[,] Table = null!;
            public System.Collections.Generic.IEnumerable<int> Sequence = null!;
            public System.Collections.Generic.IList<string> Listed = null!;
            public System.Collections.Generic.ICollection<bool> Collected = null!;
            public System.Collections.Generic.IReadOnlyCollection<Bag> Counted = null!;
            public System.Collections.Generic.IReadOnlyList<System.Collections.Generic.IReadOnlyList<double>> Grid = null!;
            public System.Collections.Generic.IReadOnlyList<Bare> Bares = null!;
            public System.Collections.Generic.IReadOnlyList<System.Collections.Generic.IReadOnlyList<Bare>> BareGrid = null!;
        }
        }

        namespace Other.System
        {
            public struct Memory<T> { }
        }
        """;

    /// <summary>The compilation the fields are read from.</summary>
    private static readonly CSharpCompilation Compilation = GeneratorRun.Compile(Source);

    /// <summary>Verifies that every type is named for the schema by the kind of value that makes it.</summary>
    /// <param name="field">The field.</param>
    /// <param name="expected">The shape name expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Text", "text")]
    [Arguments("Flag", "flag")]
    [Arguments("Number", "number")]
    [Arguments("Single", "number")]
    [Arguments("Money", "number")]
    [Arguments("Whole", "integer")]
    [Arguments("Long", "integer")]
    [Arguments("Plain", "integer")]
    [Arguments("Hue", "color")]
    [Arguments("Hues", "color[]")]
    [Arguments("Mode", "text")]
    [Arguments("MaybeMode", "text")]
    [Arguments("MaybeWhole", "integer")]
    [Arguments("Day", "date")]
    [Arguments("Time", "time")]
    [Arguments("Spot", "object")]
    [Arguments("Bag", "object")]
    [Arguments("Stats", "object")]
    [Arguments("Closed", "binding")]
    [Arguments("Template", "binding")]
    [Arguments("Bare", "binding")]
    [Arguments("Any", "binding")]
    [Arguments("Numbers", "number[]")]
    [Arguments("Table", "binding")]
    [Arguments("Sequence", "integer[]")]
    [Arguments("Listed", "text[]")]
    [Arguments("Collected", "flag[]")]
    [Arguments("Counted", "object[]")]
    [Arguments("Grid", "number[][]")]
    [Arguments("Bares", "binding")]
    [Arguments("BareGrid", "binding")]
    public async Task ShapeOf_NamesTheKindOfValue(string field, string expected)
    {
        var member = FieldOf(field);

        await Assert.That(LiteralShapes.ShapeOf(member.Type, LiteralShapes.IsColor(member))).IsEqualTo(expected);
    }

    /// <summary>Verifies that an unsigned number is a colour only when its property is taken as one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnsignedNumber_IsAColourOnlyWhenMarked()
    {
        var type = FieldOf("Hue").Type;

        await Assert.That(LiteralShapes.ShapeOf(type, true)).IsEqualTo("color");
        await Assert.That(LiteralShapes.ShapeOf(type, false)).IsEqualTo("integer");
    }

    /// <summary>Verifies that a type that is a list gives the type of its items, and any other gives none.</summary>
    /// <param name="field">The field.</param>
    /// <param name="item">The items' type expected, or an empty text for none.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Numbers", "double")]
    [Arguments("Table", "")]
    [Arguments("Sequence", "int")]
    [Arguments("Listed", "string")]
    [Arguments("Collected", "bool")]
    [Arguments("Counted", "Sample.Bag")]
    [Arguments("Grid", "System.Collections.Generic.IReadOnlyList<double>")]
    [Arguments("Text", "")]
    [Arguments("Map", "")]
    [Arguments("Bytes", "byte")]
    [Arguments("Wholes", "int")]
    [Arguments("OwnMemory", "")]
    [Arguments("Pair", "")]
    [Arguments("NestedMemory", "")]
    public async Task ItemOf_GivesTheItemsOfAList(string field, string item)
    {
        var member = FieldOf(field);

        await Assert.That(LiteralShapes.ItemOf(member.Type)?.ToDisplayString() ?? string.Empty).IsEqualTo(item);
    }

    /// <summary>Verifies that the settable properties are found for a type made with no arguments, and none for any other.</summary>
    /// <param name="field">The field.</param>
    /// <param name="names">The properties expected, joined by commas, or an empty text for none.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Bag", "Name")]
    [Arguments("Stats", "Mean,Spread")]
    [Arguments("Spot", "")]
    [Arguments("Closed", "")]
    [Arguments("Template", "")]
    [Arguments("Bare", "")]
    [Arguments("Any", "")]
    [Arguments("Map", "")]
    [Arguments("Text", "")]
    public async Task SettableMembers_AreThePublicSetters(string field, string names)
    {
        var member = FieldOf(field);

        await Assert.That(string.Join(',', LiteralShapes.SettableMembers(member.Type)?.Select(static property => property.Name) ?? [])).IsEqualTo(names);
    }

    /// <summary>Gets a field of the holder.</summary>
    /// <param name="name">The field's name.</param>
    /// <returns>The field.</returns>
    private static IFieldSymbol FieldOf(string name) => Compilation.GetTypeByMetadataName("Sample.Holder")!.GetMembers(name).OfType<IFieldSymbol>().Single();
}
