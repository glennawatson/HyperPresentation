// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks how hooks the view class writes by hand are found, and how they are called from the generated code.</summary>
public sealed class HookReaderTests
{
    /// <summary>A layout of the class Sample.View over the wide model.</summary>
    private static readonly string Layout = WideModel.Layout("""{ "type": "Label" }""");

    /// <summary>Verifies that a built hook and a bound hook the class declares are declared and called in the generated code.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Hooks_AreCalled()
    {
        const string view = """
            namespace Sample;

            public partial class View
            {
                private partial void OnBuilt(HyperPresentation.Controls.Elements.Label content) { }

                internal partial void OnBound(Wide viewModel, ReactiveUI.Primitives.Disposables.MultipleDisposable bindings) { }
            }
            """;

        var outcome = await GeneratorRun.Run(Layout, WideModel.Source, view);

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Generated).Contains("private partial void OnBuilt(");
        await Assert.That(outcome.Generated).Contains("internal partial void OnBound(");
        await Assert.That(outcome.Generated).Contains("OnBound(viewModel, bindings);");
    }

    /// <summary>Verifies that methods of the same name that are not hooks are ignored: wrong parameters, or not void.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MethodsThatAreNotHooks_AreIgnored()
    {
        const string view = """
            namespace Sample;

            public partial class View
            {
                public void OnBuilt(int one, int two) { }

                public int OnBound(Wide viewModel, ReactiveUI.Primitives.Disposables.MultipleDisposable bindings) => 0;
            }
            """;

        var outcome = await GeneratorRun.Run(Layout, WideModel.Source, view);

        await Assert.That(outcome.Generated).DoesNotContain("partial void OnBuilt");
        await Assert.That(outcome.Generated).DoesNotContain("OnBound(viewModel, bindings);");
    }
}
