// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks a member that is observable binds as itself where it is what the property takes, and gives its values elsewhere.</summary>
public sealed class ValueItselfBindingTests
{
    /// <summary>A control with a command property, a caption and an object.</summary>
    private const string Control = """
        { "class": "Sample.Pager", "control": { "properties": { "first": "command", "caption": "string", "tag": "object" } },
          "root": { "type": "Column" } }
        """;

    /// <summary>A view model whose command also gives values, as a ReactiveUI command does.</summary>
    private const string Models = """
        namespace Sample;

        public sealed class Running : System.Windows.Input.ICommand, System.IObservable<string>
        {
            public event System.EventHandler? CanExecuteChanged { add { } remove { } }
            public bool CanExecute(object? parameter) => true;
            public void Execute(object? parameter) { }
            public System.IDisposable Subscribe(System.IObserver<string> observer) => null!;
        }

        public sealed class Inner
        {
            public Inner Next { get; } = null!;
            public Running Go { get; } = null!;
        }

        public sealed class Model
        {
            public Running FirstPageCommand { get; } = null!;
            public Inner Child { get; } = null!;
        }
        """;

    /// <summary>Verifies the command property takes the command, and a string property takes what it gives.</summary>
    /// <param name="member">The control's property and its binding.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("\"first\": { \"bind\": \"FirstPageCommand\" }")]
    [Arguments("\"first\": { \"bind\": \"Child.Next.Go\" }")]
    [Arguments("\"caption\": { \"bind\": \"FirstPageCommand\" }")]
    [Arguments("\"caption\": { \"bind\": \"Child.Next.Go\" }")]
    [Arguments("\"tag\": { \"bind\": \"FirstPageCommand\" }")]
    public async Task ObservableMember_BindsByWhatIsWanted(string member)
    {
        var screen = $$"""
            { "class": "Sample.Screen", "viewModel": "Sample.Model", "root": { "type": "Sample.Pager", {{member}} } }
            """;

        var outcome = await GeneratorRun.RunFiles([new LayoutText("/project/Pager.ui.json", Control), new LayoutText("/project/Screen.ui.json", screen)], Models);

        await Assert.That(outcome.Problems.Select(static problem => problem.ToString())).IsEmpty();
        await Assert.That(outcome.Compilation.GetDiagnostics().Where(static problem => problem.Severity >= DiagnosticSeverity.Warning)).IsEmpty();
    }
}
