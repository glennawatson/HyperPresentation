// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks the patterns compiled ahead for marked properties, by compiling what is written.</summary>
public sealed class PatternGeneratorTests
{
    /// <summary>Properties of each kind of pattern, in types of several shapes, one refused and one too large for a table.</summary>
    private const string Source = """
        using System.ComponentModel.DataAnnotations;
        using HyperPresentation.Core.Patterns;

        namespace Sample;

        public static partial class Patterns
        {
            [RegularExpression("\\w+@\\w+\\.com")] public static partial TextPattern Mail { get; }
            [RegularExpression("\\b[a-z0-9_]+\\b( \\p{Lu}[^x]*)?")] public static partial TextPattern Words { get; }
            [RegularExpression("red|green|blue")] public static partial TextPattern Colour { get; }
            [RegularExpression("(?=a)a")] public static partial TextPattern Ahead { get; }
            [RegularExpression("(a|b)*a(a|b){14}")] public static partial TextPattern Large { get; }
        }

        public partial record struct Outer<T>
        {
            public partial record Inner
            {
                [RegularExpression("a+Ж?")] internal static partial TextPattern Deep { get; }
            }
        }
        """;

    /// <summary>Verifies a property in no namespace, whose pattern tells too many characters apart for a table, is written.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PatternPastATable_IsCompiledByTheProgram()
    {
        const int Distinct = 70;
        var letters = new string([.. Enumerable.Range(0, Distinct).Select(static index => (char)('Ā' + index))]);
        var attribute = $"[System.ComponentModel.DataAnnotations.RegularExpression(\"(?:{letters})+\")]";
        var source = $"public partial class Global {{ {attribute} public static partial HyperPresentation.Core.Patterns.TextPattern Many {{ get; }} }}";

        var (compilation, written) = Generate(source);

        await Assert.That(written).IsEqualTo(1);
        await Assert.That(compilation.SyntaxTrees.Last().ToString()).Contains("PatternCompiler.Compile(");
    }

    /// <summary>Verifies each property is written, compiles, and takes up a finished table where one can be made.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MarkedProperties_AreWritten()
    {
        var (compilation, written) = Generate(Source);
        var source = string.Join('\n', compilation.SyntaxTrees.Skip(1).Select(static tree => tree.ToString()));

        await Assert.That(string.Join('\n', compilation.GetDiagnostics().Where(static problem => problem.Severity == DiagnosticSeverity.Error))).IsEmpty();
        await Assert.That(written).IsEqualTo(1 + 1 + 1 + 1 + 1 + 1);
        await Assert.That(source.Split("TextPattern.FromPrebuilt(").Length - 1).IsEqualTo(1 + 1 + 1 + 1);
        await Assert.That(source.Split("PatternCompiler.Compile(\"").Length - 1).IsEqualTo(1 + 1);
        await Assert.That(source).Contains("partial record struct Outer<T>");
    }

    /// <summary>Verifies an unsupported pattern is warned about, and only that one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnsupportedPattern_IsWarnedAbout()
    {
        var (compilation, _) = Generate(Source);

        var found = await compilation.WithAnalyzers([new ApiUsageAnalyzer()]).GetAnalyzerDiagnosticsAsync();

        await Assert.That(found.Length).IsEqualTo(1);
        await Assert.That(found[0].Id).IsEqualTo("HUI104");
        await Assert.That(found[0].GetMessage(CultureInfo.InvariantCulture)).Contains("lookaround");
    }

    /// <summary>Verifies only a static partial get-only pattern property with no body is written.</summary>
    /// <param name="member">The member.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("[RegularExpression(\"a\")] public static string Text { get; } = string.Empty;")]
    [Arguments("[RegularExpression(\"a\")] public static partial string Text { get; }")]
    [Arguments("[RegularExpression(\"a\")] public partial TextPattern Code { get; }")]
    [Arguments("[RegularExpression(\"a\")] public static partial TextPattern Code { get; set; }")]
    [Arguments("[RegularExpression(\"a\")] public static TextPattern Code => null!;")]
    [Arguments("[RegularExpression(\"a\")] public static partial TextPattern Code { get; } public static partial TextPattern Code => null!;")]
    public async Task OtherMember_IsLeftAlone(string member)
    {
        var source = $"using System.ComponentModel.DataAnnotations; using HyperPresentation.Core.Patterns; public partial class Holder {{ {member} }}";

        var (_, written) = Generate(source);

        await Assert.That(written).IsEqualTo(0);
    }

    /// <summary>Runs the pattern generator.</summary>
    /// <param name="source">The source.</param>
    /// <returns>The compilation with what was written, and how many files that was.</returns>
    private static (Compilation Compilation, int Written) Generate(string source)
    {
        // The generator's assembly holds its own copy of the matcher's types, which no program that uses it references.
        var compilation = GeneratorRun.Compile(source);
        compilation = compilation.RemoveReferences(compilation.References.Where(static reference => reference.Display!.EndsWith("Controls.Generator.dll", StringComparison.Ordinal)));
        var driver = CSharpGeneratorDriver
            .Create([new PatternGenerator().AsSourceGenerator()], parseOptions: (CSharpParseOptions)compilation.SyntaxTrees[0].Options)
            .RunGeneratorsAndUpdateCompilation(compilation, out var after, out _);
        return (after, driver.GetRunResult().GeneratedTrees.Length);
    }
}
