// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using Microsoft.CodeAnalysis.Diagnostics;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks each validation attribute on an element of a project's own, from a layout and from C#.</summary>
public sealed class ValidationAttributeTests
{
    /// <summary>The layout warning for a value outside a limit.</summary>
    private const string OutOfRange = "HUI029";

    /// <summary>A length the matcher reads by a table rather than by the instructions.</summary>
    private const int TabledLength = 200;

    /// <summary>An element with a property for each attribute, and a record whose attributes are on its properties.</summary>
    private const string Form = """
        using System;
        using System.ComponentModel.DataAnnotations;
        using HyperPresentation.Controls.Elements;
        using HyperPresentation.Core.Layout;

        namespace Sample;

        public sealed record Grade([property: Range(1, 9)] int Level, [Length(1, 2)] string[] Marks);

        [System.ComponentModel.Description("m")]
        public enum Marked
        {
            One = 1,
        }

        public sealed class Extra
        {
            [MaxLength(2)] public string Code { get; set; } = "";
        }

        public sealed class Words : StringLengthAttribute
        {
            public Words() : base(1) { }
        }

        public sealed partial class Form : IGenerated
        {
            [RegularExpression("[A-Z]{2}-\\d+")] public string Serial { get; set; } = "";
            [RegularExpression("(?=a).*")] public string Ahead { get; set; } = "";
            [RegularExpression("[0-9]{3}")] public int Triple { get; set; }
            [RegularExpression("True")] public bool Yes { get; set; } = true;
            [RegularExpression("x")] public double Ratio { get; set; }
            [RegularExpression("x")] public string[] Many { get; set; } = [];
            [Required] public string? Title { get; set; }
            [Required(AllowEmptyStrings = true)] public string? Note { get; set; }
            [StringLength(4, MinimumLength = 2)] public string Code { get; set; } = "ab";
            [StringLength(4)] public int Number { get; set; }
            [MinLength(2)] public string[] Tags { get; set; } = [];
            [MinLength(1)] public string Least { get; set; } = "a";
            [MaxLength(3)] public string Short { get; set; } = "";
            [MaxLength] public string Any { get; set; } = "";
            [Length(2, 3)] public string[] Pair { get; set; } = [];
            [MaxLength(1)] public int Count { get; set; }
            [AllowedValues("a", "b")] public string Letter { get; set; } = "a";
            [AllowedValues(new object?[] { null })] public string? Nothing { get; set; }
        [DeniedValues(null!)] public string Gone { get; set; } = "";
            [AllowedValues('c', 2, true)] public string Mixed { get; set; } = "c";
            [DeniedValues("x")] public string Other { get; set; } = "";
            [Url] public string Site { get; set; } = "";
            [EmailAddress] public string Mail { get; set; } = "";
            [Phone] public string Tel { get; set; } = "";
            [CreditCard] public string Card { get; set; } = "";
            [Base64String] public string Data { get; set; } = "";
            [FileExtensions] public string Picture { get; set; } = "";
            [FileExtensions(Extensions = "txt, .md")] public string Document { get; set; } = "";
            [EnumDataType(typeof(DockSide))] public string Side { get; set; } = "Top";
            [EnumDataType(typeof(DayOfWeek))] public int Day { get; set; }
            [EnumDataType(typeof(AttributeTargets))] public int Targets { get; set; } = 1;
            [EnumDataType(typeof(AttributeTargets))] public string TargetNames { get; set; } = "Class";
            [EnumDataType(typeof(string))] public string NotAnEnum { get; set; } = "";
            [Range(typeof(DateOnly), "2026-01-01", "2026-12-31")] public DateOnly When { get; set; }
            [Range(typeof(TimeOnly), "09:00", "17:00")] public TimeOnly At { get; set; }
            [Range(typeof(string), "low", "high")] public string Level { get; set; } = "";
            [Range(0.0, 1.0, MinimumIsExclusive = true, MaximumIsExclusive = true)] public double Share { get; set; } = 0.5;
            [Range(1, 5)] public int? Stars { get; set; }
            [Range(0, 1)] public string[] Listed { get; set; } = [];
            [AllowedValues(DockSide.Top, DockSide.Left)] public DockSide Edge { get; set; } = DockSide.Top;
            [Compare(nameof(Title))] public string? Confirm { get; set; }
            [Required] public bool? Agreed { get; init; } = false;
            [DataType(DataType.Url)] public string Hint { get; set; } = "";
            [Words] public string Derived { get; set; } = "";
            [AllowedValues("a")] public string[] Chosen { get; set; } = [];
            [AllowedValues(false)] public bool Off { get; set; }
            [AllowedValues(true)] public bool On { get; set; } = true;
            [Range(typeof(string), "1", "high")] public string Upper { get; set; } = "";
            [EnumDataType(typeof(DockSide))] public bool Sided { get; set; }
            [EnumDataType(typeof(DayOfWeek))] public double Part { get; set; }
            [EnumDataType(typeof(Marked))] public int Mark { get; set; } = 1;
            public Grade? Grade { get; set; }
            [RegularExpression("x")] public DockSide Berth { get; set; }
            [RegularExpression("[a-z]+( [a-z]+)*\\b.?")] public string Prose { get; set; } = "";
            public void Rate([RegularExpression("[0-9]")] int score) { }
            public Extra? Extra { get; set; }
        }
        """;

    /// <summary>Verifies a literal an attribute refuses is warned about.</summary>
    /// <param name="members">The members written.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("\"serial\": \"ab-1\"")]
    [Arguments("\"serial\": \"AB-1x\"")]
    [Arguments("\"triple\": 12")]
    [Arguments("\"yes\": false")]
    [Arguments("\"title\": \"  \"")]
    [Arguments("\"title\": null")]
    [Arguments("\"note\": null")]
    [Arguments("\"code\": \"a\"")]
    [Arguments("\"code\": \"abcde\"")]
    [Arguments("\"tags\": [ \"a\" ]")]
    [Arguments("\"least\": \"\"")]
    [Arguments("\"short\": \"abcd\"")]
    [Arguments("\"pair\": [ \"a\" ]")]
    [Arguments("\"pair\": [ \"a\", \"b\", \"c\", \"d\" ]")]
    [Arguments("\"letter\": \"c\"")]
    [Arguments("\"nothing\": \"a\"")]
    [Arguments("\"mixed\": \"d\"")]
    [Arguments("\"other\": \"x\"")]
    [Arguments("\"site\": \"example.org\"")]
    [Arguments("\"mail\": \"a@\"")]
    [Arguments("\"tel\": \"none\"")]
    [Arguments("\"card\": \"1234\"")]
    [Arguments("\"data\": \"a\"")]
    [Arguments("\"picture\": \"a.txt\"")]
    [Arguments("\"document\": \"a.png\"")]
    [Arguments("\"side\": \"Sideways\"")]
    [Arguments("\"side\": \"Top,Left\"")]
    [Arguments("\"day\": 9")]
    [Arguments("\"targets\": 65536")]
    [Arguments("\"targetNames\": \"Class,Nothing\"")]
    [Arguments("\"when\": \"2027-01-01\"")]
    [Arguments("\"at\": \"18:00\"")]
    [Arguments("\"share\": 0")]
    [Arguments("\"share\": 1")]
    [Arguments("\"stars\": 6")]
    [Arguments("\"off\": true")]
    [Arguments("\"on\": false")]
    [Arguments("\"sided\": true")]
    [Arguments("\"part\": 1.5")]
    [Arguments("\"mark\": 2")]
    [Arguments("\"edge\": \"bottom\"")]
    [Arguments("\"grade\": { \"level\": 10, \"marks\": [ \"a\" ] }")]
    [Arguments("\"grade\": { \"level\": 1, \"marks\": [] }")]
    [Arguments("\"extra\": { \"code\": \"abc\" }")]
    public async Task RefusedLiteral_IsWarnedAbout(string members)
    {
        var outcome = await Run(members);

        await Assert.That(string.Join(',', outcome.Ids)).IsEqualTo(OutOfRange);
        await Assert.That(outcome.Errors).IsEmpty();
    }

    /// <summary>Verifies a literal the attributes take is accepted.</summary>
    /// <param name="members">The members written.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("\"note\": \"\"")]
    [Arguments("\"serial\": \"AB-12\", \"ahead\": \"\", \"triple\": 123, \"yes\": true")]
    [Arguments("\"chosen\": [ \"z\" ], \"level\": \"5\", \"upper\": \"5\", \"mark\": 1")]
    [Arguments("\"code\": \"ab\", \"number\": 123456")]
    [Arguments("\"tags\": [ \"a\", \"b\" ], \"least\": \"a\"")]
    [Arguments("\"short\": \"abc\", \"any\": \"as long as it likes\", \"count\": 5")]
    [Arguments("\"pair\": [ \"a\", \"b\" ], \"letter\": \"b\"")]
    [Arguments("\"nothing\": null, \"mixed\": \"c\", \"other\": \"y\"")]
    [Arguments("\"site\": \"https://example.org\", \"mail\": \"a@b\", \"tel\": \"+1 (555) 100-200 ext. 9\"")]
    [Arguments("\"card\": \"4111 1111-1111 1111\", \"data\": \"aGk=\", \"picture\": \"a.PNG\", \"document\": \"a.md\"")]
    [Arguments("\"side\": \"Left\", \"day\": 1, \"targets\": 6, \"targetNames\": \"Class, Struct\", \"notAnEnum\": \"z\"")]
    [Arguments("\"when\": \"2026-06-01\", \"at\": \"12:30\", \"level\": \"middling\"")]
    [Arguments("\"share\": 0.5, \"stars\": 5, \"listed\": [ \"9\" ], \"edge\": \"left\"")]
    [Arguments("\"stars\": null, \"gone\": \"x\", \"side\": \"\"")]
    [Arguments("\"confirm\": \"t\", \"hint\": \"anything\", \"derived\": \"longer than one\"")]
    [Arguments("\"grade\": { \"level\": 9, \"marks\": [ \"a\", \"b\" ] }, \"extra\": { \"code\": \"ab\" }")]
    [Arguments("\"site\": { \"bind\": \"Title\", \"mode\": \"oneTime\" }")]
    public async Task TakenLiteral_IsAccepted(string members)
    {
        var outcome = await Run(members);

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
    }

    /// <summary>Verifies a long literal, which the matcher reads by a table, is judged as a short one is.</summary>
    /// <param name="ending">What the long value ends with.</param>
    /// <param name="expected">The identifiers reported.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("", "")]
    [Arguments("9", "HUI029")]
    [Arguments("!", "")]
    [Arguments("é", OutOfRange)]
    public async Task LongLiteral_IsJudged(string ending, string expected)
    {
        var outcome = await Run($"\"prose\": \"{string.Join(' ', Enumerable.Repeat("words", 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1))}{new string('a', TabledLength)}{ending}\"");

        await Assert.That(string.Join(',', outcome.Ids)).IsEqualTo(expected);
    }

    /// <summary>Verifies a literal a pattern cannot be checked against is said to be unchecked, never refused.</summary>
    /// <param name="members">The members written.</param>
    /// <param name="reason">Part of the reason.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("\"ahead\": \"a\"", "lookaround")]
    [Arguments("\"ratio\": 2", "not text")]
    [Arguments("\"berth\": \"left\"", "not text")]
    [Arguments("\"many\": [ \"x\" ]", "not text")]
    public async Task UncheckedPattern_IsSaid(string members, string reason)
    {
        var outcome = await Run(members);

        await Assert.That(outcome.Ids.Contains("HUI033")).IsTrue();
        await Assert.That(outcome.Ids.Contains(OutOfRange)).IsFalse();
        await Assert.That(string.Join(' ', outcome.Problems.Select(static problem => problem.GetMessage(CultureInfo.InvariantCulture)))).Contains(reason);
    }

    /// <summary>Verifies a constant in C# is held to a pattern, or said to be unchecked.</summary>
    /// <param name="statement">The statement.</param>
    /// <param name="expected">The identifiers reported.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("new Form { Serial = \"ab\" };", "HUI101")]
    [Arguments("new Form { Serial = \"AB-1\", Triple = 123 };", "")]
    [Arguments("new Form { Ahead = \"a\" };", "HUI103")]
    [Arguments("new Form().Rate(12);", "HUI101")]
    [Arguments("new Form { Ahead = \"a\", Serial = \"ab\" };", "HUI101,HUI103")]
    public async Task PatternsInCode_AreChecked(string statement, string expected)
    {
        const string Start = "using HyperPresentation.Controls.Elements; namespace Sample; public static class Use { public static void Run() { ";
        var compilation = GeneratorRun.Compile(Form, $"{Start}{statement} }} }}");

        var found = await compilation.WithAnalyzers([new ApiUsageAnalyzer()]).GetAnalyzerDiagnosticsAsync();

        await Assert.That(string.Join(',', found.Select(static problem => problem.Id).Order(StringComparer.Ordinal))).IsEqualTo(expected);
    }

    /// <summary>Verifies a value compared with another must equal it, and a required member must be written.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ComparedAndRequired_AreChecked()
    {
        var differs = await Run("\"confirm\": \"other\"");
        var missing = await GeneratorRun.Run(GeneratorRun.Layout("""{ "type": "Sample.Form" }"""), GeneratorRun.Model, Form);
        var bound = await GeneratorRun.Run(
            GeneratorRun.Layout("""{ "type": "Sample.Form", "Title": { "bind": "Title", "mode": "oneTime" }, "note": "", "agreed": true }"""),
            GeneratorRun.Model,
            Form);

        await Assert.That(differs.Ids).IsEquivalentTo(["HUI031"]);
        await Assert.That(string.Join(',', missing.Ids.Distinct())).IsEqualTo("HUI032");
        await Assert.That(missing.Ids.Count).IsEqualTo(1 + 1 + 1);
        await Assert.That(bound.Ids).IsEmpty();
    }

    /// <summary>Verifies a constant or a list written out in C# that an attribute refuses is reported, and others are not.</summary>
    /// <param name="statement">The statement.</param>
    /// <param name="reported">How many problems it has.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("new Form { Title = null };", 1)]
    [Arguments("new Form { Tags = [\"a\"] };", 1)]
    [Arguments("new Form { Tags = new[] { \"a\" } };", 1)]
    [Arguments("new Form { Edge = DockSide.Bottom };", 1)]
    [Arguments("new Form { Site = \"x\", Day = 9 };", 2)]
    [Arguments("new Form { Edge = DockSide.Left, Tags = [\"a\", \"b\"], Day = 3, Title = \"t\" };", 0)]
    [Arguments("new Form { Tags = [.. given], Pair = new string[1], Code = given[0] };", 0)]
    [Arguments("new Form { Pair = System.Array.Empty<string>() };", 0)]
    public async Task ConstantsInCode_AreHeldToTheAttributes(string statement, int reported)
    {
        const string Start = "using HyperPresentation.Controls.Elements; using HyperPresentation.Core.Layout; namespace Sample; public static class Use { public static void Run(string[] given) { ";
        var compilation = GeneratorRun.Compile(Form, $"{Start}{statement} }} }}");

        var found = await compilation.WithAnalyzers([new ApiUsageAnalyzer()]).GetAnalyzerDiagnosticsAsync();

        await Assert.That(found.Count(static problem => problem.Id == "HUI101")).IsEqualTo(reported);
    }

    /// <summary>Verifies an attribute declared wrongly, which the compiler reports, neither fails the run nor adds a warning.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Range(1)")]
    [Arguments("Range")]
    [Arguments("StringLength")]
    [Arguments("Length(1)")]
    [Arguments("MinLength(1, 2)")]
    [Arguments("Compare")]
    [Arguments("EnumDataType")]
    [Arguments("RegularExpression")]
    public async Task AttributeDeclaredWrongly_IsLeftToTheCompiler(string attribute)
    {
        var source = $$"""
            using System.ComponentModel.DataAnnotations;
            using HyperPresentation.Controls.Elements;

            namespace Sample;

            public sealed partial class Broken : IGenerated
            {
                [{{attribute}}] public string Text { get; set; } = "";
            }
            """;

        var outcome = await GeneratorRun.Run(GeneratorRun.Layout("""{ "type": "Sample.Broken", "text": "abc" }"""), GeneratorRun.Model, source);

        await Assert.That(outcome.Errors).IsNotEmpty();
        await Assert.That(outcome.Ids.Where(static id => id != OutOfRange)).IsEmpty();
    }

    /// <summary>Runs a form with its required members and more.</summary>
    /// <param name="members">The members.</param>
    /// <returns>The outcome.</returns>
    private static Task<GeneratorOutcome> Run(string members)
    {
        var title = members.Contains("\"title\"", StringComparison.Ordinal) ? string.Empty : "\"title\": \"t\", ";
        var note = members.Contains("\"note\"", StringComparison.Ordinal) ? string.Empty : "\"note\": \"n\", ";
        var root = $$"""{ "type": "Sample.Form", "agreed": true, {{title}}{{note}}{{members}} }""";
        return GeneratorRun.Run(GeneratorRun.Layout(root), GeneratorRun.Model, Form);
    }
}
