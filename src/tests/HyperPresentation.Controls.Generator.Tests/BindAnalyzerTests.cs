// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks the analyzer that reports dropped bindings.</summary>
public sealed class BindAnalyzerTests
{
    /// <summary>Verifies that a call to Bind whose result is dropped is reported, and a kept or discarded one is not.</summary>
    /// <param name="statement">How the call is made.</param>
    /// <param name="reported">Whether it is reported.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("view.Bind(model);", true)]
    [Arguments("view?.Bind(model);", true)]
    [Arguments("var kept = view?.Bind(model);", false)]
    [Arguments("using var bindings = view.Bind(model);", false)]
    [Arguments("_ = view.Bind(model);", false)]
    public async Task DroppedBindings_AreReported(string statement, bool reported)
    {
        var use = $$"""
            namespace Sample;

            internal static class Use
            {
                public static void Run(View view, Model model)
                {
                    {{statement}}
                }
            }
            """;

        var outcome = await GeneratorRun.Run(GeneratorRun.Layout("""{ "type": "Button", "clicked": "Save" }"""), GeneratorRun.Model, use);
        var found = await GeneratorRun.Analyze(outcome.Compilation);

        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(found.Any(static problem => problem.Id == "HUI100")).IsEqualTo(reported);
    }

    /// <summary>Verifies that calls that only look like a generated view's Bind are not reported: other types, a delegate, other call shapes, and kept results.</summary>
    /// <param name="statement">How the call is made.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("other.Bind(model);")]
    [Arguments("Bind(model);")]
    [Arguments("System.Action<Model> Bind = static _ => { }; Bind(model);")]
    [Arguments("var calls = new System.Action<Model>[1]; calls[0](model);")]
    [Arguments("marked.Bind(model);")]
    [Arguments("var kept = view.Bind(model);")]
    [Arguments("other.Rebind(model);")]
    [Arguments("new Disposing().Bind(model);")]
    [Arguments("new Disposing().Bind(model);")]
    public async Task OtherCalls_AreNotReported(string statement)
    {
        var use = $$"""
            namespace Sample;

            internal sealed class Other
            {
                public System.IDisposable Bind(Model model) => null!;
                public void Rebind(Model model) { }
            }

            [System.Obsolete]
            internal sealed class Marked
            {
                public System.IDisposable Bind(Model model) => null!;
            }

            internal sealed class Disposing : System.IDisposable
            {
                public System.IDisposable Bind(Model model) => this;
                public void Dispose() { }
            }

            internal static class Use
            {
                public static void Run(View view, Model model, Other other, Marked marked)
                {
                    {{statement}}
                }

                private static void Bind(Model model) { }
            }
            """;

        var outcome = await GeneratorRun.Run(GeneratorRun.Layout("""{ "type": "Button", "clicked": "Save" }"""), GeneratorRun.Model, use);
        var found = await GeneratorRun.Analyze(outcome.Compilation);

        await Assert.That(found.Any(static problem => problem.Id == "HUI100")).IsFalse();
    }

    /// <summary>Verifies that in a project without the controls the analyzer reports nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WithoutTheControls_NothingIsReported()
    {
        var compilation = GeneratorRun.CompileWithoutHyperPresentation("class C { void Bind() { } void M() { Bind(); } }");

        var found = await GeneratorRun.Analyze(compilation);

        await Assert.That(found).IsEmpty();
    }
}
