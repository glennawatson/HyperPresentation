// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Controls.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace HyperPresentation.Controls.Analyzers.Tests;

/// <summary>Checks how a literal JSON value is written as C# for each type of property, and how a value that does not fit is refused.</summary>
public sealed class ValueReaderTests
{
    /// <summary>The prefix of a tree item's C#.</summary>
    private const string Tree = "new global::HyperPresentation.Controls.Elements.TreeNode(";

    /// <summary>The prefix of a point's C#.</summary>
    private const string PointOf = "new global::Sample.Point(";

    /// <summary>The origin argument of the shapes the tests write.</summary>
    private const string OriginOf = $"Origin: {PointOf}X: 1, Y: 2)";

    /// <summary>The prefix of a shape's C#.</summary>
    private const string ShapeOf = "new global::Sample.Shape(";

    /// <summary>The namespace of the elements.</summary>
    private const string Chords = "global::HyperPresentation.Controls.Elements.";

    /// <summary>The namespace of keys.</summary>
    private const string Inputs = "global::HyperPresentation.Core.Input.";

    /// <summary>A class with a field of each type the reader knows, and some it does not.</summary>
    private const string Holder = """
        namespace Sample;

        [System.Diagnostics.DebuggerDisplay("mode")]
        public enum Mode { Plain, Wide }

        [System.Flags]
        public enum Keys { None = 0, Shift = 1, Control = 2 }

        public sealed class Box<T> { }

        public sealed record Point(int X, int Y);

        public sealed record Shape(string Name, Point? Corner, Point Origin, System.Collections.Generic.IReadOnlyList<string> Tags, int Sides = 4);

        public sealed class Ring
        {
            public Ring(ref int size) { }
        }

        public readonly record struct Pair(int First, int Second);

        public sealed class Word
        {
            public Word(string text) { }
        }

        public sealed class Code
        {
            public static Code Parse(string text) => new();
            public static string Parse(string text, int radix) => text;
        }

        public abstract class Hidden
        {
            public Hidden(string text) { }
        }

        public sealed class Bag
        {
            public string Name { get; set; } = "";
            public double Weight { get; set; }
            public System.Collections.Generic.IReadOnlyList<double> Values { get; set; } = [];
            public Bag? Inner { get; set; }
            public int Limit { get; init; }
            public int @event { get; set; }
            public int Locked { get; }
            public int Tracked { get; private set; }
            internal int Skipped { get; set; }
            public int this[int index] { get => index; set { } }
            public static int Shared { get; set; }
        }

        public sealed class Late
        {
            public Late Parse(int number) => this;
            public static Late Parse(string text, int radix) => new();
            public static string Parse(int number, int more) => "";
            private static Late Parse(string text, bool quiet) => new();
            public static Late Parse(string text) => new();
        }

        public sealed class Needy
        {
            public Needy(int size) { }
            public int Size { get; set; }
        }

        public abstract class Template
        {
            public int Size { get; set; }
        }

        public sealed class Closed
        {
            private Closed() { }
            public int Size { get; set; }
        }

        public sealed class Bare { }

        public sealed class Holder
        {
            public uint Hue { get; set; }
            public System.Collections.Generic.IReadOnlyList<uint> Hues { get; set; } = null!;
            public Point Spot = null!;
            public Point? MaybeSpot;
            public Point[] Spots = null!;
            public Shape Outline = null!;
            public Ring Loop = null!;
            public Pair Duo;
            public Word Said = null!;
            public Code Coded = null!;
            public Hidden Secret = null!;
            public HyperPresentation.Controls.Elements.KeyChord Chord;
            public string S = "";
            public bool B;
            public double D;
            public float F;
            public decimal M;
            public int I;
            public long L;
            public uint U;
            public Mode E;
            public Mode? NE;
            public Keys K;
            public int? NI;
            public System.DateOnly Date;
            public System.DateOnly? NDate;
            public System.TimeOnly Time;
            public HyperPresentation.Controls.Elements.TreeNode Node = null!;
            public string[] Strings = null!;
            public System.Collections.Generic.IReadOnlyList<string> Names = null!;
            public System.Collections.Generic.IReadOnlyList<System.Collections.Generic.IReadOnlyList<string>> Rows = null!;
            public System.Collections.Generic.List<int> Ints = null!;
            public System.Collections.Generic.Dictionary<string, int> Map = null!;
            public object Any = null!;
            public Box<int> Boxed = null!;
            public Bag Bag = null!;
            public Bag[] Bags = null!;
            public System.Collections.Generic.IReadOnlyList<Bag> BagList = null!;
            public System.Collections.Generic.IReadOnlyList<double> Numbers = null!;
            public System.Collections.Generic.IReadOnlyList<int> Whole = null!;
            public System.Collections.Generic.IReadOnlyList<bool> Flags = null!;
            public System.Collections.Generic.IReadOnlyList<System.DateOnly> Days = null!;
            public System.Collections.Generic.IReadOnlyList<System.Collections.Generic.IReadOnlyList<double>> Grid = null!;
            public Late Late = null!;
            public Needy Needy = null!;
            public Template Template = null!;
            public Closed Closed = null!;
            public Bare Bare = null!;
        }
        """;

    /// <summary>The compilation the fields are read from.</summary>
    private static readonly CSharpCompilation Compilation = GeneratorRun.Compile(Holder);

    /// <summary>Verifies that a value that fits a type is written as the C# for it.</summary>
    /// <param name="field">The field whose type the value goes into.</param>
    /// <param name="json">The value.</param>
    /// <param name="expected">The C# expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("S", "\"hi\"", "\"hi\"")]
    [Arguments("B", "true", "true")]
    [Arguments("B", "false", "false")]
    [Arguments("D", "1.5", "1.5")]
    [Arguments("F", "1.5", "1.5f")]
    [Arguments("M", "1.5", "1.5m")]
    [Arguments("I", "12", "12")]
    [Arguments("L", "12", "12")]
    [Arguments("NI", "5", "5")]
    [Arguments("U", "7", "7u")]
    [Arguments("D", "99999999999999999999", "99999999999999999999d")]
    [Arguments("I", "-2147483648", "-2147483648")]
    [Arguments("Hue", "7", "7u")]
    [Arguments("Hue", "\"#3D6FB6\"", "0xFF3D6FB6u")]
    [Arguments("Hue", "\"#803D6FB6\"", "0x803D6FB6u")]
    [Arguments("Hue", "\"#abcdef\"", "0xFFABCDEFu")]
    [Arguments("Hues", """["#3D6FB6", 5]""", "new uint[] { 0xFF3D6FB6u, 5u, }")]
    [Arguments("E", "\"wide\"", "global::Sample.Mode.Wide")]
    [Arguments("NE", "\"Plain\"", "global::Sample.Mode.Plain")]
    [Arguments("K", "\"control\"", "global::Sample.Keys.Control")]
    [Arguments("K", "\"control, shift\"", "(global::Sample.Keys.Control | global::Sample.Keys.Shift)")]
    [Arguments("K", "\"Shift,Control\"", "(global::Sample.Keys.Shift | global::Sample.Keys.Control)")]
    [Arguments("Date", "\"2026-03-15\"", "new global::System.DateOnly(2026, 3, 15)")]
    [Arguments("NDate", "\"2026-03-15\"", "new global::System.DateOnly(2026, 3, 15)")]
    [Arguments("Time", "\"14:30\"", "new global::System.TimeOnly(14, 30)")]
    [Arguments("Node", "\"Leaf\"", $"{Tree}\"Leaf\")")]
    [Arguments("Node", """{ "text": "Folder" }""", $"{Tree}Text: \"Folder\", Children: [])")]
    [Arguments("Node", """{ "text": "Folder", "children": [] }""", $"{Tree}Text: \"Folder\", Children: new global::HyperPresentation.Controls.Elements.TreeNode[] {{ }})")]
    [Arguments("Strings", """["a", "b"]""", "new string[] { \"a\", \"b\", }")]
    [Arguments("Names", """["a"]""", "new string[] { \"a\", }")]
    [Arguments("Rows", """[["a"]]""", "new global::System.Collections.Generic.IReadOnlyList<string>[] { new string[] { \"a\", }, }")]
    [Arguments("Numbers", "[1, 2.5]", "new double[] { 1, 2.5, }")]
    [Arguments("Numbers", "[]", "new double[] { }")]
    [Arguments("Whole", "[1, -2]", "new int[] { 1, -2, }")]
    [Arguments("Flags", "[true, false]", "new bool[] { true, false, }")]
    [Arguments("Days", """["2026-03-15"]""", "new global::System.DateOnly[] { new global::System.DateOnly(2026, 3, 15), }")]
    [Arguments("Grid", "[[1], [2, 3]]", "new global::System.Collections.Generic.IReadOnlyList<double>[] { new double[] { 1, }, new double[] { 2, 3, }, }")]
    [Arguments("Needy", """{ "size": 3 }""", "new global::Sample.Needy(size: 3)")]
    [Arguments("Late", "\"x\"", "global::Sample.Late.Parse(\"x\")")]
    [Arguments("Bag", """{ "event": 5 }""", "new global::Sample.Bag { @event = 5, }")]
    [Arguments("Bag", "{}", "new global::Sample.Bag { }")]
    [Arguments("Bag", """{ "name": "a", "weight": 1.5, "values": [1, 2], "limit": 3 }""", "new global::Sample.Bag { Name = \"a\", Weight = 1.5, Values = new double[] { 1, 2, }, Limit = 3, }")]
    [Arguments("Bag", """{ "Name": "a" }""", "new global::Sample.Bag { Name = \"a\", }")]
    [Arguments("Bag", """{ "inner": { "name": "b" } }""", "new global::Sample.Bag { Inner = new global::Sample.Bag { Name = \"b\", }, }")]
    [Arguments("Bags", """[{ "name": "a" }, { "weight": 2 }]""", "new global::Sample.Bag[] { new global::Sample.Bag { Name = \"a\", }, new global::Sample.Bag { Weight = 2, }, }")]
    [Arguments("BagList", """[{ "values": [] }]""", "new global::Sample.Bag[] { new global::Sample.Bag { Values = new double[] { }, }, }")]
    public async Task Literal_WritesTheValue(string field, string json, string expected)
    {
        var written = Write(field, json);

        await Assert.That(written.Code).IsEqualTo(expected);
        await Assert.That(written.Ids).IsEmpty();
    }

    /// <summary>Verifies that an object is written as a call of the type's fullest constructor, and a text as its parser or text constructor.</summary>
    /// <param name="field">The field whose type the value goes into.</param>
    /// <param name="json">The value.</param>
    /// <param name="expected">The C# expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Spot", """{ "x": 1, "y": 2 }""", $"{PointOf}X: 1, Y: 2)")]
    [Arguments("Spot", """{ "Y": 2, "x": 1 }""", $"{PointOf}Y: 2, X: 1)")]
    [Arguments("MaybeSpot", """{ "x": 1, "y": 2 }""", $"{PointOf}X: 1, Y: 2)")]
    [Arguments("Spots", """[{ "x": 1, "y": 2 }]""", $"new global::Sample.Point[] {{ {PointOf}X: 1, Y: 2), }}")]
    [Arguments("Duo", """{ "first": 1 }""", "new global::Sample.Pair(First: 1, Second: default)")]
    [Arguments("Spot", """{ "x": 1 }""", $"{PointOf}X: 1, Y: default)")]
    [Arguments("Outline", """{ "name": "n", "origin": { "x": 1, "y": 2 } }""", $"{ShapeOf}Name: \"n\", {OriginOf}, Corner: null, Tags: [])")]
    [Arguments("Outline", """{ "name": "n", "origin": { "x": 1, "y": 2 }, "sides": 3 }""", $"{ShapeOf}Name: \"n\", {OriginOf}, Sides: 3, Corner: null, Tags: [])")]
    [Arguments("Said", "\"hi\"", "new global::Sample.Word(\"hi\")")]
    [Arguments("Said", """{ "text": "hi" }""", "new global::Sample.Word(text: \"hi\")")]
    [Arguments("Coded", "\"x\"", "global::Sample.Code.Parse(\"x\")")]
    [Arguments("Chord", "\"Ctrl+S\"", $"{Chords}KeyChord.Parse(\"Ctrl+S\")")]
    [Arguments("Chord", """{ "key": "enter", "modifiers": "control" }""", $"new {Chords}KeyChord(Key: {Inputs}Key.Enter, Modifiers: {Inputs}KeyModifiers.Control)")]
    public Task Literal_WritesTheConstructor(string field, string json, string expected) => Literal_WritesTheValue(field, json, expected);

    /// <summary>Verifies that an object or text that no constructor or parser takes is refused, with a wrong value report.</summary>
    /// <param name="field">The field whose type the value goes into.</param>
    /// <param name="json">The value.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Outline", """{ "name": "n" }""")]
    [Arguments("Spot", """{ "x": 1, "y": 2, "z": 3 }""")]
    [Arguments("Spot", """{ "x": 1, "X": 2, "y": 3 }""")]
    [Arguments("Spot", """{ "x": "a", "y": 1 }""")]
    [Arguments("Spot", "5")]
    [Arguments("Spot", "\"text\"")]
    [Arguments("Spot", "[]")]
    [Arguments("Loop", "{}")]
    [Arguments("Secret", "\"x\"")]
    [Arguments("Secret", """{ "text": "x" }""")]
    [Arguments("Coded", "{}")]
    [Arguments("Chord", "5")]
    public Task Literal_RefusesTheConstructor(string field, string json) => Literal_RefusesTheValue(field, json);

    /// <summary>Verifies that members and values that do not fit a settable object or a list of numbers are refused, and say why.</summary>
    /// <param name="field">The field whose type the value goes into.</param>
    /// <param name="json">The value.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Numbers", "1")]
    [Arguments("Numbers", "[\"a\"]")]
    [Arguments("Numbers", "[1, \"a\"]")]
    [Arguments("Numbers", "[[1]]")]
    [Arguments("Whole", "[1.5]")]
    [Arguments("Flags", "[1]")]
    [Arguments("Days", "[\"soon\"]")]
    [Arguments("Bag", "5")]
    [Arguments("Bag", "[]")]
    [Arguments("Bag", "\"text\"")]
    [Arguments("Bag", """{ "weight": "heavy" }""")]
    [Arguments("Bag", """{ "values": [true] }""")]
    [Arguments("Bag", """{ "zzz": 1 }""")]
    [Arguments("Bag", """{ "name": "a", "Name": "b" }""")]
    [Arguments("Bag", """{ "locked": 1 }""")]
    [Arguments("Bag", """{ "tracked": 1 }""")]
    [Arguments("Bag", """{ "skipped": 1 }""")]
    [Arguments("Bag", """{ "shared": 1 }""")]
    [Arguments("Bag", """{ "item": 1 }""")]
    [Arguments("Bags", "[5]")]
    [Arguments("Bags", """[{ "zzz": 1 }]""")]
    [Arguments("Template", "{}")]
    [Arguments("Closed", "{}")]
    [Arguments("Bare", "{}")]
    public async Task Literal_RefusesTheListOrSettableObject(string field, string json)
    {
        var written = Write(field, json);

        await Assert.That(written.Code).IsNull();
        await Assert.That(written.Messages).IsNotEmpty();
    }

    /// <summary>Verifies that a member that is no parameter is reported with the members the type has.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Literal_AnUnknownMemberNamesTheRealOnes()
    {
        var written = Write("Spot", """{ "x": 1, "y": 2, "z": 3 }""");

        await Assert.That(written.Messages).Contains("'z' is not a member of Sample.Point; it has: x, y");
    }

    /// <summary>Verifies that a member a settable type does not have is reported with the properties it does, in layout casing and leaving out what an object cannot set.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Literal_AnUnknownPropertyNamesTheSettableOnes()
    {
        var written = Write("Bag", """{ "zzz": 1 }""");

        await Assert.That(written.Messages).Contains("'zzz' is not a member of Sample.Bag; it has: name, weight, values, inner, limit, event");
    }

    /// <summary>Verifies that a property written twice, and one whose value does not fit, are reported by name.</summary>
    /// <param name="json">The value.</param>
    /// <param name="message">The message expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""{ "name": "a", "Name": "b" }""", "'Name' is written twice")]
    [Arguments("""{ "weight": "heavy" }""", "'weight' does not fit double")]
    public async Task Literal_ASettablePropertyThatIsWrongIsReportedByName(string json, string message)
    {
        var written = Write("Bag", json);

        await Assert.That(written.Messages).Contains(message);
    }

    /// <summary>Verifies that a parameter left out and with nothing to take is reported by name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Literal_ALeftOutParameterIsReported()
    {
        var written = Write("Outline", """{ "name": "n" }""");

        await Assert.That(written.Messages).Contains("Sample.Shape needs 'origin'");
    }

    /// <summary>Verifies that a tree item with children is written with each child.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Literal_WritesTreeChildren()
    {
        var written = Write("Node", """{ "text": "Folder", "children": [ "a", { "text": "b" } ] }""");

        const string children = $"new {Chords}TreeNode[] {{ {Tree}\"a\"), {Tree}Text: \"b\", Children: []), }}";

        await Assert.That(written.Code).Contains($"{Tree}Text: \"Folder\", Children: {children})");
    }

    /// <summary>Verifies that a value that does not fit the type is refused, with a wrong value report.</summary>
    /// <param name="field">The field whose type the value goes into.</param>
    /// <param name="json">The value.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("S", "1")]
    [Arguments("S", "true")]
    [Arguments("S", "null")]
    [Arguments("S", "{}")]
    [Arguments("S", "[]")]
    [Arguments("B", "\"x\"")]
    [Arguments("D", "\"x\"")]
    [Arguments("F", "true")]
    [Arguments("M", "\"1\"")]
    [Arguments("I", "1.5")]
    [Arguments("I", "1e2")]
    [Arguments("I", "1E2")]
    [Arguments("L", "1.5")]
    [Arguments("I", "4294967295")]
    [Arguments("L", "99999999999999999999")]
    [Arguments("D", "1e400")]
    [Arguments("F", "1e39")]
    [Arguments("M", "1e400")]
    [Arguments("U", "99999999999")]
    [Arguments("U", "1.5")]
    [Arguments("U", "\"123456\"")]
    [Arguments("U", "true")]
    [Arguments("Hue", "\"#GGGGGG\"")]
    [Arguments("Hue", "\"#12345\"")]
    [Arguments("Hue", "\"#/12345\"")]
    [Arguments("Hue", "\"#:12345\"")]
    [Arguments("Hue", "\"#@12345\"")]
    [Arguments("Hue", "\"#`12345\"")]
    [Arguments("Hue", "\"123456\"")]
    [Arguments("Hue", "true")]
    [Arguments("Hues", """["#3D6FB6", "no"]""")]
    [Arguments("E", "1")]
    [Arguments("Date", "5")]
    [Arguments("Date", "\"2026-3-15\"")]
    [Arguments("Date", "\"2026-02-30\"")]
    [Arguments("Time", "\"25:00\"")]
    [Arguments("Time", "9")]
    [Arguments("Node", "5")]
    [Arguments("Node", """{ "other": 1, "text": "Folder" }""")]
    [Arguments("Node", """{ "children": [] }""")]
    [Arguments("Node", """{ "text": 1 }""")]
    [Arguments("Node", """{ "text": "a", "children": 5 }""")]
    [Arguments("Node", """{ "text": "a", "children": [ 5 ] }""")]
    [Arguments("Strings", "\"x\"")]
    [Arguments("Strings", "[1]")]
    [Arguments("Strings", """["a", 1, ["b"], { "c": 2 }, "d"]""")]
    [Arguments("Ints", "[1]")]
    [Arguments("Map", "[1]")]
    [Arguments("Any", "[1]")]
    [Arguments("Boxed", "[1]")]
    public async Task Literal_RefusesTheValue(string field, string json)
    {
        var written = Write(field, json);

        await Assert.That(written.Code).IsNull();
        await Assert.That(written.Ids).Contains(Diagnostics.WrongValue.Id);
    }

    /// <summary>Verifies that an enum name that is not a member is reported by name, as well as refused.</summary>
    /// <param name="field">The field whose enum the value goes into.</param>
    /// <param name="json">The value.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("E", "\"zzz\"")]
    [Arguments("E", "\"plain, wide\"")]
    [Arguments("K", "\"control, zzz\"")]
    [Arguments("K", "\"control,\"")]
    public async Task Literal_UnknownEnumMemberIsReported(string field, string json)
    {
        var written = Write(field, json);

        await Assert.That(written.Code).IsNull();
        await Assert.That(written.Ids).Contains(Diagnostics.UnknownEnumMember.Id);
    }

    /// <summary>Verifies that the report says what kind of value was found.</summary>
    /// <param name="json">The value.</param>
    /// <param name="kind">The kind's name expected in the message.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("{}", "object")]
    [Arguments("[]", "array")]
    [Arguments("\"x\"", "string")]
    [Arguments("1.5", "number")]
    [Arguments("null", "null")]
    [Arguments("true", "true or false")]
    public async Task Literal_TheReportNamesTheKind(string json, string kind)
    {
        var written = Write("I", json);

        await Assert.That(written.Messages.Single()).Contains($"A JSON {kind} cannot");
    }

    /// <summary>Verifies a number read for a plain unsigned value, such as a command's parameter, is written as an unsigned literal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Literal_OfAnUnsignedParameter_IsAnUnsignedNumber()
    {
        var context = new LayoutContext(new("/project/View.ui.json", "5"), KnownSymbols.From(Compilation)!, [], static _ => { }, CancellationToken.None);
        using var stream = new LayoutStream("5");
        _ = stream.Read();

        await Assert.That(ValueReader.Literal(context, stream.Value(), Compilation.GetSpecialType(SpecialType.System_UInt32), false)).IsEqualTo("5u");
    }

    /// <summary>Verifies that only a property, parameter or field can hold colours.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsColor_OfAType_IsFalse() =>
        await Assert.That(LiteralShapes.IsColor(Compilation.GetSpecialType(SpecialType.System_UInt32))).IsFalse();

    /// <summary>Verifies a class that lists nothing asks for no generated members.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Declared_WithoutABaseList_IsNone()
    {
        var compilation = GeneratorRun.Compile("class Plain { }");
        var tree = compilation.SyntaxTrees.First(static tree => tree.ToString() == "class Plain { }");
        var root = await tree.GetRootAsync();
        var declaration = root.DescendantNodes().OfType<Microsoft.CodeAnalysis.CSharp.Syntax.ClassDeclarationSyntax>().Single();
        var model = compilation.GetSemanticModel(tree);

        await Assert.That(GeneratedShapes.Declared(declaration, model.GetDeclaredSymbol(declaration)!, model, CancellationToken.None))
            .IsEqualTo(GeneratedShapes.None);
    }

    /// <summary>Writes a value for the type of one of the holder's fields.</summary>
    /// <param name="field">The field.</param>
    /// <param name="json">The value.</param>
    /// <returns>What came back.</returns>
    private static Written Write(string field, string json)
    {
        var holder = Compilation.GetTypeByMetadataName("Sample.Holder")!;
        var member = holder.GetMembers(field).Single();
        var type = member is IPropertySymbol property ? property.Type : ((IFieldSymbol)member).Type;
        var problems = new List<Diagnostic>();
        var context = new LayoutContext(new("/project/View.ui.json", json), KnownSymbols.From(Compilation)!, [], problems.Add, CancellationToken.None);
        using var stream = new LayoutStream(json);
        _ = stream.Read();
        var code = ValueReader.Literal(context, stream, type, LiteralShapes.IsColor(member));
        return new(code, [.. problems.Select(static problem => problem.Id)], [.. problems.Select(static problem => problem.GetMessage(CultureInfo.InvariantCulture))]);
    }

    /// <summary>What writing a value gave.</summary>
    /// <param name="Code">The C#, or <see langword="null"/>.</param>
    /// <param name="Ids">The ids of what was reported.</param>
    /// <param name="Messages">The reports' messages.</param>
    private sealed record Written(string? Code, IReadOnlyList<string> Ids, IReadOnlyList<string> Messages);
}
