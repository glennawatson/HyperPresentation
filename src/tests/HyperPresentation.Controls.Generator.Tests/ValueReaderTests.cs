// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks how a literal JSON value is written as C# for each type of property, and how a value that does not fit is refused.</summary>
public sealed class ValueReaderTests
{
    /// <summary>The prefix of a tree item's C#.</summary>
    private const string Tree = "new global::HyperPresentation.Controls.Elements.TreeNode(";

    /// <summary>A class with a field of each type the reader knows, and some it does not.</summary>
    private const string Holder = """
        namespace Sample;

        public enum Mode { Plain, Wide }

        public sealed class Box<T> { }

        public sealed class Holder
        {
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
    [Arguments("U", "\"#3D6FB6\"", "0xFF3D6FB6u")]
    [Arguments("U", "\"#803D6FB6\"", "0x803D6FB6u")]
    [Arguments("U", "\"#abcdef\"", "0xFFABCDEFu")]
    [Arguments("E", "\"wide\"", "global::Sample.Mode.Wide")]
    [Arguments("NE", "\"Plain\"", "global::Sample.Mode.Plain")]
    [Arguments("Date", "\"2026-03-15\"", "new global::System.DateOnly(2026, 3, 15)")]
    [Arguments("NDate", "\"2026-03-15\"", "new global::System.DateOnly(2026, 3, 15)")]
    [Arguments("Time", "\"14:30\"", "new global::System.TimeOnly(14, 30)")]
    [Arguments("Node", "\"Leaf\"", $"{Tree}\"Leaf\")")]
    [Arguments("Node", """{ "text": "Folder" }""", $"{Tree}\"Folder\")")]
    [Arguments("Node", """{ "other": 1, "text": "Folder" }""", $"{Tree}\"Folder\")")]
    [Arguments("Node", """{ "text": "Folder", "children": [] }""", $"{Tree}\"Folder\", new global::HyperPresentation.Controls.Elements.TreeNode[] {{ }})")]
    [Arguments("Strings", """["a", "b"]""", "new string[] { \"a\", \"b\", }")]
    [Arguments("Names", """["a"]""", "new string[] { \"a\", }")]
    [Arguments("Rows", """[["a"]]""", "new global::System.Collections.Generic.IReadOnlyList<string>[] { new string[] { \"a\", }, }")]
    public async Task Literal_WritesTheValue(string field, string json, string expected)
    {
        var written = Write(field, json);

        await Assert.That(written.Code).IsEqualTo(expected);
        await Assert.That(written.Ids).IsEmpty();
    }

    /// <summary>Verifies that a tree item with children is written with each child.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Literal_WritesTreeChildren()
    {
        var written = Write("Node", """{ "text": "Folder", "children": [ "a", { "text": "b" } ] }""");

        await Assert.That(written.Code).Contains($"{Tree}\"Folder\", new global::HyperPresentation.Controls.Elements.TreeNode[] {{ {Tree}\"a\"), {Tree}\"b\"), }})");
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
    [Arguments("U", "\"#GGGGGG\"")]
    [Arguments("U", "\"#12345\"")]
    [Arguments("U", "\"#/12345\"")]
    [Arguments("U", "\"#:12345\"")]
    [Arguments("U", "\"#@12345\"")]
    [Arguments("U", "\"#`12345\"")]
    [Arguments("U", "\"123456\"")]
    [Arguments("U", "true")]
    [Arguments("E", "1")]
    [Arguments("Date", "5")]
    [Arguments("Date", "\"2026-3-15\"")]
    [Arguments("Date", "\"2026-02-30\"")]
    [Arguments("Time", "\"25:00\"")]
    [Arguments("Time", "9")]
    [Arguments("Node", "5")]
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
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Literal_UnknownEnumMemberIsReported()
    {
        var written = Write("E", "\"zzz\"");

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

    /// <summary>Writes a value for the type of one of the holder's fields.</summary>
    /// <param name="field">The field.</param>
    /// <param name="json">The value.</param>
    /// <returns>What came back.</returns>
    private static Written Write(string field, string json)
    {
        var holder = Compilation.GetTypeByMetadataName("Sample.Holder")!;
        var type = ((IFieldSymbol)holder.GetMembers(field).Single()).Type;
        var problems = new List<Diagnostic>();
        var context = new LayoutContext(new("/project/View.ui.json", json), KnownSymbols.From(Compilation)!, [], problems.Add);
        using var stream = new LayoutStream(json);
        _ = stream.Read();
        var code = ValueReader.Literal(context, stream, type);
        return new(code, [.. problems.Select(static problem => problem.Id)], [.. problems.Select(static problem => problem.GetMessage(CultureInfo.InvariantCulture))]);
    }

    /// <summary>What writing a value gave.</summary>
    /// <param name="Code">The C#, or <see langword="null"/>.</param>
    /// <param name="Ids">The ids of what was reported.</param>
    /// <param name="Messages">The reports' messages.</param>
    private sealed record Written(string? Code, IReadOnlyList<string> Ids, IReadOnlyList<string> Messages);
}
