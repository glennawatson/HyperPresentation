// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis.Diagnostics;

namespace HyperPresentation.Controls.Analyzers.Tests;

/// <summary>Checks the problems reported for C# that compiles and then fails or is changed at run time.</summary>
public sealed class ApiUsageAnalyzerTests
{
    /// <summary>Verifies a constant outside a declared limit is reported.</summary>
    /// <param name="statements">The statements.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("var bar = new ProgressBar { Value = 1.5 };")]
    [Arguments("var grid = new Grid(); grid.Columns = 0;")]
    [Arguments("var label = new Label { Width = -1 };")]
    [Arguments("var cache = new HyperPresentation.Controls.Sheets.TileCache(0);")]
    [Arguments("var cache = new HyperPresentation.Controls.Sheets.TileCache(1); cache.BudgetBytes = -5;")]
    [Arguments("host.ShowToast(\"\", InfoKind.Error);")]
    public async Task ConstantOutsideLimits_IsReported(string statements) => await Assert.That(await Ids(statements)).IsEquivalentTo(["HUI101"]);

    /// <summary>Verifies an element added where it already has a place is reported.</summary>
    /// <param name="statements">The statements.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("var a = new Column(); var child = new Label(); a.Add(child); a.Add(child);")]
    [Arguments("var a = new Column(); var b = new Row(); var child = new Label(); a.Add(child); child.Text = \"x\"; b.Add(child);")]
    [Arguments("var a = new Column(); a.Add(a);")]
    public async Task ElementAddedTwice_IsReported(string statements) => await Assert.That(await Ids(statements)).IsEquivalentTo(["HUI102"]);

    /// <summary>Verifies C# that runs as written is accepted.</summary>
    /// <param name="statements">The statements.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("var bar = new ProgressBar { Value = 1 }; bar.Value = shown.Width;")]
    [Arguments("var label = new Label { Width = double.NaN, Text = \"\" };")]
    [Arguments("host.ShowToast(\"Saved\", InfoKind.Success);")]
    [Arguments("var a = new Column(); a.Add(new Label()); a.Add(new Label());")]
    [Arguments("var a = new Column(); var one = new Label(); var two = new Label(); a.Add(one); a.Add(two);")]
    [Arguments("var a = new Column(); var child = new Label(); a.Add(child); a.Remove(child); a.Add(child);")]
    [Arguments("var a = new Column(); var child = new Label(); a.Add(child); child = new Label(); a.Add(child);")]
    [Arguments("var a = new Column(); var child = new Label(); if (shown.IsVisible) { a.Add(child); } else { a.Add(child); }")]
    [Arguments("var list = new System.Collections.Generic.List<Label>(); var child = new Label(); list.Add(child); list.Add(child);")]
    public async Task ValidUse_IsAccepted(string statements) => await Assert.That(await Ids(statements)).IsEmpty();

    /// <summary>Verifies a pattern to be compiled ahead that is not supported is warned about, and only that one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnsupportedPattern_IsWarnedAbout()
    {
        var compilation = GeneratorRun.Compile("""
            using System.ComponentModel.DataAnnotations;
            using HyperPresentation.Core.Patterns;

            public static partial class Patterns
            {
                [RegularExpression("red|green|blue")] public static partial TextPattern Colour { get; }
                [RegularExpression("(?=a)a")] public static partial TextPattern Ahead { get; }
            }
            """);

        var found = await compilation.WithAnalyzers([new ApiUsageAnalyzer()]).GetAnalyzerDiagnosticsAsync();

        await Assert.That(found.Length).IsEqualTo(1);
        await Assert.That(found[0].Id).IsEqualTo("HUI104");
        await Assert.That(found[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture)).Contains("lookaround");
    }

    /// <summary>Verifies nothing is checked in a project without the controls.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WithoutTheControls_NothingIsReported()
    {
        var compilation = GeneratorRun.CompileWithoutHyperPresentation("class C { void M() { var x = 1; } }");

        var reported = await compilation.WithAnalyzers([new ApiUsageAnalyzer()]).GetAnalyzerDiagnosticsAsync();

        await Assert.That(reported).IsEmpty();
    }

    /// <summary>Runs the analyzer over statements in a method that has an element host.</summary>
    /// <param name="statements">The statements.</param>
    /// <returns>The ids reported.</returns>
    private static async Task<IReadOnlyList<string>> Ids(string statements)
    {
        var compilation = GeneratorRun.Compile($$"""
            using HyperPresentation.Controls.Elements;

            public static class Use
            {
                public static void Run(ElementHost host, Label shown)
                {
                    {{statements}}
                }
            }
            """);
        var errors = compilation.GetDiagnostics().Where(static problem => problem.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error);
        await Assert.That(errors).IsEmpty();

        var reported = await compilation.WithAnalyzers([new ApiUsageAnalyzer()]).GetAnalyzerDiagnosticsAsync();
        return [.. reported.Select(static problem => problem.Id)];
    }
}
