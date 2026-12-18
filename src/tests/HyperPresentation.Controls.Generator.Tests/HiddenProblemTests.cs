// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks the generator reports a bad layout's problems itself where the compiler would hide what the analyzer reports.</summary>
public sealed class HiddenProblemTests
{
    /// <summary>A hand-written half that completes the class with a hook.</summary>
    private const string Hook = """
        namespace Sample
        {
            public sealed partial class Screen
            {
                partial void OnBound(Model viewModel, ReactiveUI.Primitives.Disposables.MultipleDisposable bindings) { }
            }

            public sealed class Model
            {
            }
        }
        """;

    /// <summary>A hand-written half that completes nothing.</summary>
    private const string NoHook = "namespace Sample { public sealed partial class Screen { } public sealed class Model { } }";

    /// <summary>A layout with a property no element has.</summary>
    private const string Bad = """{ "class": "Sample.Screen", "viewModel": "Sample.Model", "root": { "type": "Column", "nothing": 1 } }""";

    /// <summary>A layout with icons and a property no element has.</summary>
    private const string BadWithIcons = """{ "class": "Sample.Screen", "root": { "type": "Column", "iconName": "open", "nothing": 1 } }""";

    /// <summary>A layout whose class cannot be read.</summary>
    private const string NoClass = """{ "root": """;

    /// <summary>A good layout.</summary>
    private const string Good = """{ "class": "Sample.Screen", "viewModel": "Sample.Model", "root": { "type": "Column" } }""";

    /// <summary>Verifies the problem is reported by the generator exactly when it would otherwise be hidden.</summary>
    /// <param name="layout">Which layout.</param>
    /// <param name="hooked">Whether the class writes a hook.</param>
    /// <param name="expected">Whether the generator reports.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Bad, true, true)]
    [Arguments(Bad, false, false)]
    [Arguments(BadWithIcons, false, true)]
    [Arguments(NoClass, false, true)]
    [Arguments(Good, true, false)]
    public async Task Generator_ReportsWhatWouldBeHidden(string layout, bool hooked, bool expected)
    {
        var driver = CSharpGeneratorDriver.Create(
            [new LayoutGenerator().AsSourceGenerator()],
            [new LayoutText("/project/Views/Screen.ui.json", layout)],
            new(LanguageVersion.Preview),
            new ProjectProperties([]));

        _ = driver.RunGeneratorsAndUpdateCompilation(GeneratorRun.Compile(hooked ? Hook : NoHook), out _, out var reported);

        await Assert.That(reported.Any(static problem => problem.Severity == DiagnosticSeverity.Error)).IsEqualTo(expected);
    }
}
