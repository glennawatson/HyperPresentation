// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using Microsoft.CodeAnalysis.CSharp;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Makes any mix of calls that are, or only look like, a generated view's <c>Bind</c>, and checks exactly the dropped bindings are reported.</summary>
public sealed class BindAnalyzerFuzzTests
{
    /// <summary>The most calls in one method.</summary>
    private const int MostCalls = 5;

    /// <summary>The call shapes: a generated view's Bind, and calls that only look like one.</summary>
    private static readonly CallShape[] Calls =
    [
        new("view.Bind(model)", true, true),
        new("view?.Bind(model)", true, true),
        new("other.Bind(model)", true, false),
        new("marked.Bind(model)", true, false),
        new("Bind(model)", false, false),
        new("other.Rebind(model)", false, false),
        new("calls[0](model)", false, false),
        new("holder.Bind(model)", false, false),
        new("missing.Bind(model)", false, false),
    ];

    /// <summary>The way each call is kept or dropped: as it is, or assigned.</summary>
    private static readonly string[] Keeps = [string.Empty, "_ = ", "kept = "];

    /// <summary>Verifies the calls reported are exactly the dropped results of a generated view's Bind.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCalls_ReportOnlyDroppedBindings()
    {
        var outcome = await GeneratorRun.Run(GeneratorRun.Layout("""{ "type": "Button", "clicked": "Save" }"""), GeneratorRun.Model);
        var options = new CSharpParseOptions(LanguageVersion.Preview);

        await Gen.Select(Gen.Int[0, Calls.Length - 1], Gen.Int[0, Keeps.Length - 1], static (call, keep) => new Written(Calls[call], Keeps[keep])).Array[0, MostCalls].SampleAsync(
            async calls =>
            {
                var statements = new List<string>();
                var expected = 0;
                foreach (var written in calls)
                {
                    var keep = written.Call.HasResult ? written.Keep : string.Empty;
                    statements.Add($"{keep}{written.Call.Text};");
                    expected += written.Call.Reported && keep.Length == 0 ? 1 : 0;
                }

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

                    internal sealed class Holder
                    {
                        public System.Action<Model> Bind = null!;
                    }

                    internal static class Use
                    {
                        public static void Run(View view, Model model, Other other, Marked marked, System.Action<Model>[] calls, Holder holder)
                        {
                            System.IDisposable kept = null!;
                            {{string.Join('\n', statements)}}
                        }

                        private static void Bind(Model model) { }
                    }
                    """;
                var found = await GeneratorRun.Analyze(outcome.Compilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText(use, options)));
                return found.Count(static problem => problem.Id == "HUI100") == expected;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(outcome.Problems).IsEmpty();
    }

    /// <summary>Verifies that without the controls no call is reported, whatever it is named.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public Task AnyCalls_WithoutTheControls_ReportNothing() =>
        Gen.OneOf("Bind", "Rebind", "Unbind").Array[0, MostCalls].SampleAsync(
            static async names =>
            {
                var calls = string.Join(" ", names.Select(static name => $"{name}();"));
                var use = $"class C {{ void Bind() {{ }} void Rebind() {{ }} void Unbind() {{ }} void M() {{ {calls} }} }}";
                return (await GeneratorRun.Analyze(GeneratorRun.CompileWithoutHyperPresentation(use))).IsEmpty;
            },
            iter: FuzzCounts.CostlyIterations);

    /// <summary>A way of writing a call.</summary>
    /// <param name="Text">The call.</param>
    /// <param name="HasResult">Whether it returns something that could be kept.</param>
    /// <param name="Reported">Whether dropping its result is reported.</param>
    private sealed record CallShape(string Text, bool HasResult, bool Reported);

    /// <summary>A call as it is written.</summary>
    /// <param name="Call">The call.</param>
    /// <param name="Keep">What its result is assigned to.</param>
    private sealed record Written(CallShape Call, string Keep);
}
