// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Generator;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Analyzers.Tests;

/// <summary>Checks how a layout file is read: its class, view model and root, and each way the file can be refused.</summary>
public sealed class LayoutReaderTests
{
    /// <summary>The root element of most layouts.</summary>
    private const string Root = """{ "type": "Label" }""";

    /// <summary>Verifies that a layout that cannot be read is reported with the rule it breaks.</summary>
    /// <param name="layout">The layout text.</param>
    /// <param name="id">The report's id.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("[]", "HUI001")]
    [Arguments("", "HUI001")]
    [Arguments("{ \"class\": \"Sample.View\", \"root\": { \"type\": \"Label\" } } 5", "HUI001")]
    [Arguments("{ \"class\": \"Sample.View\" ", "HUI001")]
    [Arguments($$"""{ "root": {{Root}} }""", "HUI002")]
    [Arguments($$"""{ "class": 5, "root": {{Root}} }""", "HUI002")]
    [Arguments($$"""{ "class": "1Bad", "root": {{Root}} }""", "HUI002")]
    [Arguments($$"""{ "class": "Sample.1Bad", "root": {{Root}} }""", "HUI002")]
    [Arguments($$"""{ "class": "1Bad.View", "root": {{Root}} }""", "HUI002")]
    [Arguments($$"""{ "class": "Sample.View", "viewModel": 5, "root": {{Root}} }""", "HUI008")]
    [Arguments($$"""{ "class": "Sample.View", "viewModel": "", "root": {{Root}} }""", "HUI008")]
    [Arguments($$"""{ "class": "Sample.View", "viewModel": "Sample.Missing", "root": {{Root}} }""", "HUI008")]
    [Arguments("""{ "class": "Sample.View" }""", "HUI018")]
    [Arguments("""{ "root": { "type": "Label" } }""", "HUI002")]
    [Arguments($$"""{ "class": "Sample.View", "extra": 1, "root": {{Root}} }""", "HUI021")]
    public async Task Layout_IsReported(string layout, string id)
    {
        var outcome = await AnalyzerRun.Run(layout, WideModel.Source);

        await Assert.That(outcome.Ids).Contains(id);
    }

    /// <summary>Verifies that a class with no namespace is built, and a schema reference is allowed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Layout_ClassWithNoNamespaceIsBuilt()
    {
        var outcome = await AnalyzerRun.Run($$"""{ "$schema": "x", "class": "View", "root": {{Root}} }""", WideModel.Source);

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Generated).Contains("class View");
    }

    /// <summary>Verifies that a layout of a project that does not reference the controls is reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Layout_WithoutTheControlsIsReported()
    {
        var problems = new List<Diagnostic>();
        var result = LayoutReader.Read(new("/project/Views/View.ui.json", "{}"), null, [], string.Empty, problems.Add, CancellationToken.None);

        await Assert.That(result).IsEqualTo(new(null, null));
        await Assert.That(problems.Select(static problem => problem.Id)).IsEquivalentTo([Diagnostics.NoControls.Id]);
        await Assert.That(LayoutReader.Read(new("/project/Views/View.ui.json", "{}"), null, [], string.Empty, CancellationToken.None)).IsEqualTo(result);
    }
}
