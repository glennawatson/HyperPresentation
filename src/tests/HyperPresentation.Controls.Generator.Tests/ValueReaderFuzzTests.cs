// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Gives the value reader any JSON value for any type of property, and checks what it writes compiles and what it refuses is reported.</summary>
public sealed class ValueReaderFuzzTests
{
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

    /// <summary>The fields a value may be written for.</summary>
    private static readonly string[] Fields =
    [
        "S", "B", "D", "F", "M", "I", "L", "U", "E", "NE", "NI", "Date", "NDate", "Time", "Node", "Strings", "Names", "Rows", "Ints", "Map", "Any", "Boxed",
    ];

    /// <summary>Single values: ones some type takes, and ones close to them that none does.</summary>
    private static readonly string[] Single =
    [
        "null",
        "true",
        "false",
        "0",
        "1",
        "-1",
        "12",
        "1.5",
        "1e2",
        "1E2",
        "7",
        "99999999999",
        "4294967295",
        "\"\"",
        "\"hi\"",
        "\"wide\"",
        "\"Plain\"",
        "\"zzz\"",
        "\"#3D6FB6\"",
        "\"#803D6FB6\"",
        "\"#abcdef\"",
        "\"#GGGGGG\"",
        "\"#12345\"",
        "\"#/12345\"",
        "\"#:12345\"",
        "\"#@12345\"",
        "\"#`12345\"",
        "\"123456\"",
        "\"2026-03-15\"",
        "\"2026-3-15\"",
        "\"2026-02-30\"",
        "\"14:30\"",
        "\"25:00\"",
        "\"a\\\"b\"",
        "99999999999999999999",
        "-2147483649",
        "1e39",
        "1e400",
        "{}",
        "[]",
    ];

    /// <summary>Gets one of the single values.</summary>
    private static Gen<string> Scalars { get; } = Gen.Int[0, Single.Length - 1].Select(static index => Single[index]);

    /// <summary>Gets values, up to two levels of arrays and tree items.</summary>
    private static Gen<string> Values { get; } = Gen.Recursive<string>(static (depth, self) => depth > 1
        ? Scalars
        : Gen.OneOf(
            Scalars,
            self.Array[0, 3].Select(static items => $"[{string.Join(", ", items)}]"),
            Gen.Select(self, self.Array[0, 2], static (text, children) => $$"""{ "text": {{text}}, "children": [{{string.Join(", ", children)}}] }"""),
            Gen.Select(self, self, static (first, second) => $$"""{ "other": {{first}}, "text": {{second}} }"""),
            self.Select(static children => $$"""{ "children": {{children}} }""")));

    /// <summary>Verifies every value is written as C# that compiles into its field, or refused with a report.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyValue_IsWrittenOrReported()
    {
        var checkedCases = 0;
        var compilation = GeneratorRun.Compile(Holder);
        var symbols = KnownSymbols.From(compilation)!;
        foreach (var field in Fields)
        {
            foreach (var value in Single)
            {
                await Assert.That(WritesOrReports(compilation, symbols, field, value)).IsTrue();
            }
        }

        Gen.Select(Gen.Int[0, Fields.Length - 1], Values).Sample(
            (index, json) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return WritesOrReports(compilation, symbols, Fields[index], json);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Writes a value for a field and checks the outcome.</summary>
    /// <param name="compilation">The compilation holding the fields.</param>
    /// <param name="symbols">The known types.</param>
    /// <param name="field">The field.</param>
    /// <param name="json">The value.</param>
    /// <returns><see langword="true"/> when the value was written as C# that compiles, or refused with a report.</returns>
    private static bool WritesOrReports(CSharpCompilation compilation, KnownSymbols symbols, string field, string json)
    {
        var type = ((IFieldSymbol)compilation.GetTypeByMetadataName("Sample.Holder")!.GetMembers(field).Single()).Type;
        var problems = new List<Diagnostic>();
        var context = new LayoutContext(new("/project/View.ui.json", json), symbols, [], problems.Add);
        using var stream = new LayoutStream(json);
        _ = stream.Read();
        if (ValueReader.Literal(context, stream, type) is not { } code)
        {
            return problems.Count > 0;
        }

        var options = new CSharpParseOptions(LanguageVersion.Preview);
        var use = CSharpSyntaxTree.ParseText($"static class Use {{ static void Set(Sample.Holder holder) => holder.{field} = {code}; }}", options);
        var errors = compilation.AddSyntaxTrees(use).GetSemanticModel(use).GetDiagnostics().Where(static problem => problem.Severity == DiagnosticSeverity.Error);
        return problems.Count == 0 && !errors.Any();
    }
}
