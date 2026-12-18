// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks a layout can hand a tab view's hovered tab to its view model.</summary>
public sealed class TabHoverLayoutTests
{
    /// <summary>A view model with a command for the hovered tab.</summary>
    private const string Model = """
        namespace Sample;

        public sealed class Model
        {
            public System.Windows.Input.ICommand? Preview { get; set; }
        }
        """;

    /// <summary>Verifies the signal runs a command of the view model.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HoveredTabChanged_RunsACommand()
    {
        var run = await GeneratorRun.Run(GeneratorRun.Layout("""{ "type": "TabView", "hoveredTabChanged": { "command": "Preview" } }"""), Model);

        await Assert.That(run.Problems).IsEmpty();
        await Assert.That(run.Errors).IsEmpty();
    }
}
