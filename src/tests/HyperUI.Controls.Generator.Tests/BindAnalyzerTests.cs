// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperUI.Controls.Generator.Tests;

/// <summary>Checks the analyzer that reports dropped bindings.</summary>
public sealed class BindAnalyzerTests
{
    /// <summary>Verifies that a call to Bind whose result is dropped is reported, and a kept or discarded one is not.</summary>
    /// <param name="statement">How the call is made.</param>
    /// <param name="reported">Whether it is reported.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("view.Bind(model);", true)]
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

        var outcome = GeneratorRun.Run(GeneratorRun.Layout("""{ "type": "Button", "clicked": "Save" }"""), GeneratorRun.Model, use);
        var found = await GeneratorRun.Analyze(outcome.Compilation);

        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(found.Any(static problem => problem.Id == "HUI100")).IsEqualTo(reported);
    }
}
