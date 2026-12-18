// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks a command's literal parameter written into an unsigned number, which is not taken as a colour.</summary>
public sealed class UnsignedParameterTests
{
    /// <summary>A view model with a command that takes an unsigned number.</summary>
    private const string Model = """
        namespace Sample;

        public sealed class Unsigned
        {
            public UnsignedCommand Run { get; } = new();
        }

        public sealed class UnsignedCommand : System.Windows.Input.ICommand
        {
            public event System.EventHandler? CanExecuteChanged { add { } remove { } }
            public bool CanExecute(object? parameter) => true;
            public void Execute(object? parameter) { }
            public void Execute(uint count) { }
        }
        """;

    /// <summary>Verifies only a whole number the type holds is written.</summary>
    /// <param name="value">The parameter as written.</param>
    /// <param name="accepted">Whether it is accepted.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("7", true)]
    [Arguments("1.5", false)]
    [Arguments("-1", false)]
    [Arguments("99999999999", false)]
    public async Task UnsignedParameter_TakesOnlyAWholeNumberItHolds(string value, bool accepted)
    {
        var root = $$"""{ "type": "Button", "clicked": { "command": "Run", "parameter": {{value}} } }""";
        var layout = $$"""{ "class": "Sample.View", "viewModel": "Sample.Unsigned", "root": {{root}} }""";

        var outcome = await GeneratorRun.Run(layout, Model);

        await Assert.That(outcome.Ids.Contains("HUI005")).IsEqualTo(!accepted);
    }
}
