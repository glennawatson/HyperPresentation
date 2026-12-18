// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using CsCheck;
using HyperPresentation.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Gives the value reader any JSON value for any type of property, and checks what it writes compiles and what it refuses is reported.</summary>
public sealed partial class ValueReaderFuzzTests
{
    /// <summary>A class with a field of each type the reader knows, and some it does not.</summary>
    private const string Holder = """
        namespace Sample;

        public enum Mode { Plain, Wide }

        [System.Flags]
        public enum Keys { None = 0, Shift = 1, Control = 2 }

        public sealed class Box<T> { }

        public sealed record Point(int X, int Y);

        public sealed record Shape(string Name, Point? Corner, Point Origin, System.Collections.Generic.IReadOnlyList<string> Tags, int Sides = 4);

        public sealed class Holder
        {
            public uint Hue { get; set; }
            public Point Spot = null!;
            public Shape Outline = null!;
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
        }
        """;

    /// <summary>How many times the shared count of values is tried, so every type meets every kind of value.</summary>
    private const int Rounds = 4;

    /// <summary>The most digits of a long number.</summary>
    private const int MostDigits = 25;

    /// <summary>The largest exponent written.</summary>
    private const int MostExponent = 400;

    /// <summary>How far from the end of a number type a value may land.</summary>
    private const int Near = 2;

    /// <summary>The characters of a colour without alpha.</summary>
    private const int RgbLength = 6;

    /// <summary>The fewest and most characters of a colour, near the six and eight that one has.</summary>
    private const int FewestShades = 4;

    /// <summary>The most characters of a colour.</summary>
    private const int MostShades = 9;

    /// <summary>The fields a value may be written for.</summary>
    private static readonly string[] Fields =
    [
        "S", "B", "D", "F", "M", "I", "L", "U", "E", "NE", "K", "NI", "Date", "NDate", "Time", "Node", "Strings", "Names", "Rows", "Ints", "Map", "Any", "Boxed", "Hue", "Spot", "Outline",
    ];

    /// <summary>Gets JSON's words.</summary>
    private static Gen<string> Words { get; } = Gen.OneOf("null", "true", "false");

    /// <summary>Gets numbers: small ones, any one, ones at the ends of the number types, long ones and ones with exponents.</summary>
    private static Gen<string> Numbers { get; } = Gen.OneOf(
        Gen.Int[-Near, MostDigits].Select(static value => value.ToString(CultureInfo.InvariantCulture)),
        Gen.Long.Select(static value => value.ToString(CultureInfo.InvariantCulture)),
        Gen.Double.Select(static value => value.ToString("R", CultureInfo.InvariantCulture)),
        Gen.Select(Gen.OneOf((decimal)int.MinValue, int.MaxValue, uint.MaxValue, long.MaxValue), Gen.Int[-Near, Near], static (end, step) => (end + step).ToString(CultureInfo.InvariantCulture)),
        Gen.Char['1', '9'].Array[1, MostDigits].Select(static digits => new string(digits)),
        Gen.Select(Gen.Int[1, Near], Gen.OneOf("e", "E"), Gen.Int[0, MostExponent], static (first, mark, power) => string.Create(CultureInfo.InvariantCulture, $"{first}{mark}{power}")));

    /// <summary>Gets text: any, words some types take, colours, dates and times, right and wrong.</summary>
    private static Gen<string> Texts { get; } = Gen.OneOf(
            Gen.String,
            Gen.OneOf("hi", "wide", "Plain", "Wide", string.Empty),
            Gen.Select(Gen.Bool, Gen.String[Gen.Char["0123456789abcdefABCDEFG/:@`"], FewestShades, MostShades], static (marked, shades) => marked ? $"#{shades}" : shades),
            Gen.Select(Gen.Int[0, MostExponent + MostExponent + MostExponent], Gen.Int[0, MostDigits], Gen.Int[0, MostDigits + MostDigits], static (year, month, day) =>
                string.Create(CultureInfo.InvariantCulture, $"{year + MostExponent:0000}-{month:00}-{day:00}")),
            Gen.Select(Gen.Int[0, MostExponent], Gen.Int[0, MostDigits], Gen.Int[0, MostDigits], static (year, month, day) => string.Create(CultureInfo.InvariantCulture, $"{year}-{month}-{day}")),
            Gen.Select(Gen.Int[0, MostDigits + MostDigits], Gen.Int[0, MostExponent], static (hour, minute) => string.Create(CultureInfo.InvariantCulture, $"{hour:00}:{minute:00}")))
        .Select(static value => JsonSerializer.Serialize(value, ValueJson.Default.String));

    /// <summary>Gets one value that is not an array or an object.</summary>
    private static Gen<string> Scalars { get; } = Gen.OneOf(Words, Numbers, Texts, Gen.OneOf("{}", "[]"));

    /// <summary>Gets values, up to two levels of arrays and tree items.</summary>
    private static Gen<string> Values { get; } = Gen.Recursive<string>(static (depth, self) => depth > 1
        ? Scalars
        : Gen.OneOf(
            Scalars,
            self.Array[0, 3].Select(static items => $"[{string.Join(", ", items)}]"),
            Gen.Select(self, self.Array[0, 2], static (text, children) => $$"""{ "text": {{text}}, "children": [{{string.Join(", ", children)}}] }"""),
            Gen.Select(self, self, static (first, second) => $$"""{ "other": {{first}}, "text": {{second}} }"""),
            self.Select(static children => $$"""{ "children": {{children}} }"""),
            Gen.Select(self, self, static (across, down) => $$"""{ "x": {{across}}, "Y": {{down}} }"""),
            Gen.Select(self, self, self, static (name, origin, tags) => $$"""{ "name": {{name}}, "origin": { "x": 1, "y": {{origin}} }, "tags": {{tags}} }""")));

    /// <summary>Verifies every value is written as C# that compiles into its field, or refused with a report.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyValue_IsWrittenOrReported()
    {
        var checkedCases = 0;
        var compilation = GeneratorRun.Compile(Holder);
        var symbols = KnownSymbols.From(compilation)!;

        // Numbers too large for a floating point field and colours of the right length are rare by chance, so they are added.
        var large = Gen.Select(
            Gen.OneOf("D", "F", "M", "I", "L"),
            Gen.OneOf("1e40", "-1e40", "1e400", "-1e400", "1.5", "99999999999999999999999999999999", "7"),
            static (field, json) => new Written(Array.IndexOf(Fields, field), json));
        var trees = Gen.Select(Gen.OneOf("\"a\"", "3"), Gen.Int[0, RgbLength]).Select(static node => new Written(
            Array.IndexOf(Fields, "Node"),
            $$"""{ "text": {{node.Item1}}, "children": [{{string.Join(", ", Enumerable.Repeat("\"b\"", node.Item2))}}] }"""));
        var colors = Gen.String[Gen.Char["09afAF/:@`gG"], RgbLength, RgbLength].Select(static shades => new Written(Array.IndexOf(Fields, "Hue"), $"\"#{shades}\""));
        var any = Gen.Select(Gen.Int[0, Fields.Length - 1], Values, static (field, json) => new Written(field, json));

        // Lists of enum names, known and not, for the flags enum and the plain one.
        var combined = Gen.Select(
            Gen.OneOf("K", "E"),
            Gen.OneOf("none", "shift", "Control", "wide", "other", string.Empty).Array[1, Near + Near],
            Gen.OneOf(",", ", "),
            static (field, names, separator) => new Written(Array.IndexOf(Fields, field), $"\"{string.Join(separator, names)}\""));
        Gen.Frequency((FuzzCounts.Common, any), (FuzzCounts.Rare, large), (FuzzCounts.Rare, colors), (FuzzCounts.Rare, trees), (FuzzCounts.Rare, combined)).Sample(
            written =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return WritesOrReports(compilation, symbols, Fields[written.Field], written.Json);
            },
            iter: FuzzCounts.Iterations * Rounds);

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
        var member = compilation.GetTypeByMetadataName("Sample.Holder")!.GetMembers(field).Single();
        var type = member is IPropertySymbol property ? property.Type : ((IFieldSymbol)member).Type;
        var problems = new List<Diagnostic>();
        var context = new LayoutContext(new("/project/View.ui.json", json), symbols, [], problems.Add, CancellationToken.None);
        using var stream = new LayoutStream(json);
        _ = stream.Read();
        if (ValueReader.Literal(context, stream, type, LiteralShapes.IsColor(member)) is not { } code)
        {
            return problems.Count > 0;
        }

        var options = new CSharpParseOptions(LanguageVersion.Preview);
        var use = CSharpSyntaxTree.ParseText($"static class Use {{ static void Set(Sample.Holder holder) => holder.{field} = {code}; }}", options);
        var errors = compilation.AddSyntaxTrees(use).GetSemanticModel(use).GetDiagnostics().Where(static problem => problem.Severity == DiagnosticSeverity.Error);
        return problems.Count == 0 && !errors.Any();
    }

    /// <summary>Writes generated text as JSON.</summary>
    [JsonSerializable(typeof(string))]
    private sealed partial class ValueJson : JsonSerializerContext;

    /// <summary>A value and the field it is written for.</summary>
    /// <param name="Field">The field&apos;s index.</param>
    /// <param name="Json">The value.</param>
    private sealed record Written(int Field, string Json);
}
