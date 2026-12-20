// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using HyperPresentation.Controls.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace HyperPresentation.Controls.Analyzers.Tests;

/// <summary>Checks the diagnostics a project's <c>app.ui.json</c> raises, and that it is never taken for a layout.</summary>
public sealed class AppDescriptionAnalyzerTests
{
    /// <summary>Where the description is.</summary>
    private const string Path = "/project/app.ui.json";

    /// <summary>A description with nothing wrong that names a main layout.</summary>
    private const string Good = """{ "name": "A", "id": "a.b", "version": "1.0", "mainLayout": "Views/Main.ui.json" }""";

    /// <summary>Verifies a good description with its layout raises nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GoodDescription_RaisesNothing()
    {
        var found = await Check(new LayoutText(Path, Good), new LayoutText("/project/Views/Main.ui.json", "{}"), new LayoutText("/project/notes.txt", "x"));

        await Assert.That(found).IsEmpty();
    }

    /// <summary>Verifies a missing layout, a bad member and a second description are each raised.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Problems_AreRaisedAtTheirPlace()
    {
        const string Bad = """
            { "name": "A", "id": "a.b", "version": "1.0",
              "mainLayout": "Views/Gone.ui.json", "colour": 1, "publisher": 2,
              "theme": "x", "languages": ["en","en"], "permissions": [], "window": { "width": 1, "minimumWidth": 2 },
              "macos": { "usageDescriptions": { "camera": "c" } } }
            """;

        var found = await Check(new LayoutText(Path, Bad), new LayoutText("/project/other/app.ui.json", Good));

        await Assert.That(string.Join(' ', found.Select(static problem => problem.Id).Order(StringComparer.Ordinal)))
            .IsEqualTo("HUI201 HUI202 HUI204 HUI205 HUI206 HUI206 HUI207 HUI208");
        var unknown = found.Single(static problem => problem.Id == "HUI201");
        await Assert.That(unknown.Location.GetLineSpan().StartLinePosition.Line).IsEqualTo(1);
    }

    /// <summary>Verifies text that is not JSON and a file with a required member missing are raised.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnreadableAndIncomplete_AreRaised()
    {
        var unreadable = await Check(new LayoutText(Path, "{"));
        var incomplete = await Check(new LayoutText(Path, "{}"));

        await Assert.That(unreadable.Single().Id).IsEqualTo("HUI200");
        await Assert.That(incomplete.All(static problem => problem.Id == "HUI203")).IsTrue();
        await Assert.That(new AppDescriptionAnalyzer().SupportedDiagnostics.Length).IsEqualTo(1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1);
    }

    /// <summary>Verifies the description is not read as a layout.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Description_IsNotALayout()
    {
        await Assert.That(LayoutSources.IsLayout(Path)).IsFalse();
        await Assert.That(LayoutSources.IsLayout("/project/Views/Main.ui.json")).IsTrue();
        await Assert.That(LayoutSources.IsLayout("/project/Views/Main.json")).IsFalse();
    }

    /// <summary>Runs the analyzer over a project's files.</summary>
    /// <param name="files">The files.</param>
    /// <returns>What was raised.</returns>
    private static Task<ImmutableArray<Diagnostic>> Check(params LayoutText[] files) =>
        GeneratorRun.Compile("public class C { }")
            .WithAnalyzers([new AppDescriptionAnalyzer()], new AnalyzerOptions([.. files]))
            .GetAnalyzerDiagnosticsAsync();
}
