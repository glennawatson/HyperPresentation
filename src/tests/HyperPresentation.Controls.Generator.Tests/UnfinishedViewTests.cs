// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>
/// Checks the generator declares the class of a layout with an error and reports nothing: a class that cannot be declared would
/// stop the compiler before it shows what the analyzer reports.
/// </summary>
public sealed class UnfinishedViewTests
{
    /// <summary>A property no element has, and all that follows it.</summary>
    private const string BadRoot = """ "root": { "type": "Column", "nothing": 1 } }""";

    /// <summary>The head of a layout bound to a view model.</summary>
    private const string Head = """{ "class": "Sample.Screen", "viewModel": "Sample.Model", """;

    /// <summary>A view model.</summary>
    private const string Model = "namespace Sample { public sealed class Model { } }";

    /// <summary>Hand-written halves that complete the class with hooks, one with an access modifier and one without.</summary>
    private const string Hooks = """
        namespace Sample;

        public sealed partial class Screen
        {
            private partial void OnBuilt(HyperPresentation.Controls.Elements.Column content) { }

            partial void OnBound(Model viewModel, ReactiveUI.Primitives.Disposables.MultipleDisposable bindings) { }
        }
        """;

    /// <summary>Verifies the hand-written half of a layout with an error, or of one that is cut short, still compiles.</summary>
    /// <param name="layout">The layout.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Head + BadRoot)]
    [Arguments(Head + """ "root": { "type": "Column" """)]
    [Arguments("""{ "class": "Sample.Screen", "viewModel": "Sample.Gone", """ + BadRoot)]
    public async Task HandWrittenHalf_StillCompiles(string layout)
    {
        var outcome = GeneratorRun.Run(layout, Model, Hooks);

        await Assert.That(outcome.GeneratorProblems).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Generated).Contains("private partial void OnBuilt(global::HyperPresentation.Controls.Elements.Column content);");
        await Assert.That(outcome.Generated).DoesNotContain("Content =>");
    }

    /// <summary>Verifies code that names the view still compiles when the view has no hand-written half and no namespace.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ViewWithNoHandWrittenHalf_CanStillBeNamed()
    {
        var outcome = GeneratorRun.Run("""{ "class": "Plain", """ + BadRoot, "internal sealed class Holder { public Plain? View { get; set; } }");

        await Assert.That(outcome.GeneratorProblems).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Generated).DoesNotContain("void On");
    }

    /// <summary>Verifies a layout whose class cannot be told declares nothing.</summary>
    /// <param name="layout">The layout.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""{ "root": """)]
    [Arguments("""{ "class": "Sample.Screen" """)]
    [Arguments("""{ "class": "not a name", "root": { "type": "Column" } }""")]
    public async Task LayoutWithNoClass_DeclaresNothing(string layout)
    {
        var outcome = GeneratorRun.Run(layout, Model);

        await Assert.That(outcome.GeneratorProblems).IsEmpty();
        await Assert.That(outcome.Generated).IsEmpty();
    }

    /// <summary>Verifies two broken layouts of one class declare it once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TwoLayoutsOfOneClass_DeclareItOnce()
    {
        var outcome = GeneratorRun.RunFiles([new LayoutText("/project/A.ui.json", Head + BadRoot), new LayoutText("/project/B.ui.json", Head + BadRoot)], Model);

        await Assert.That(outcome.GeneratorProblems).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Generated.Split("partial class Screen").Length - 1).IsEqualTo(1);
    }
}
