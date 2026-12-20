// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Generator;

namespace HyperPresentation.Controls.Analyzers.Tests;

/// <summary>Checks how an element's signal is joined to a view model member, and each way that can be refused, with the property reading that goes with it.</summary>
public sealed class SignalReaderTests
{
    /// <summary>Verifies that a signal that reaches a method or an observer is written, with the code that carries it.</summary>
    /// <param name="root">The element.</param>
    /// <param name="code">What the generated code holds.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""{ "type": "Button", "clicked": "Save" }""", "_ => viewModel.Save()")]
    [Arguments("""{ "type": "Button", "clicked": { "bind": "Save" } }""", "_ => viewModel.Save()")]
    [Arguments("""{ "type": "Slider", "valueChanged": "Set" }""", "value => viewModel.Set(value)")]
    [Arguments("""{ "type": "Slider", "valueChanged": "Doubles" }""", "value => viewModel.Doubles.OnNext(value)")]
    public async Task Signal_IsWritten(string root, string code)
    {
        var outcome = await WideModel.Run(root);

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Generated).Contains(code);
    }

    /// <summary>Verifies that a signal that cannot reach its target is reported with the rule it breaks.</summary>
    /// <param name="root">The element.</param>
    /// <param name="id">The report's id.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""{ "type": "Button", "clicked": "Pick" }""", "HUI012")]
    [Arguments("""{ "type": "Button", "clicked": "Send" }""", "HUI012")]
    [Arguments("""{ "type": "Slider", "valueChanged": "Sink" }""", "HUI012")]
    [Arguments("""{ "type": "Slider", "valueChanged": "Ints" }""", "HUI012")]
    [Arguments("""{ "type": "Slider", "valueChanged": "Count" }""", "HUI012")]
    [Arguments("""{ "type": "Button", "clicked": "FromFace" }""", "HUI012")]
    [Arguments("""{ "type": "Slider", "valueChanged": "ByRef" }""", "HUI012")]
    [Arguments("""{ "type": "Slider", "valueChanged": "ByOut" }""", "HUI012")]
    [Arguments("""{ "type": "Slider", "valueChanged": "Generic" }""", "HUI012")]
    [Arguments("""{ "type": "Button", "clicked": "Anything" }""", "HUI012")]
    [Arguments("""{ "type": "Button", "clicked": "Nothing" }""", "HUI009")]
    [Arguments("""{ "type": "Button", "clicked": 5 }""", "HUI005")]
    [Arguments("""{ "type": "Button", "clicked": null }""", "HUI005")]
    [Arguments("""{ "type": "Button", "clicked": {} }""", "HUI005")]
    [Arguments("""{ "type": "Button", "clicked": { "bind": 5 } }""", "HUI005")]
    [Arguments("""{ "type": "Button", "clicked": "two words" }""", "HUI005")]
    public async Task Signal_IsReported(string root, string id)
    {
        var outcome = await WideModel.Run(root);

        await Assert.That(outcome.Ids).Contains(id);
    }

    /// <summary>Verifies that a signal in a layout with no view model is reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NoViewModel_IsReported()
    {
        const string layout = """{ "class": "Sample.View", "root": { "type": "Button", "clicked": "Save" } }""";

        var outcome = await AnalyzerRun.Run(layout, WideModel.Source);

        await Assert.That(outcome.Ids).Contains(Diagnostics.NoViewModel.Id);
    }

    /// <summary>Verifies that a property that is neither settable nor a signal is reported as unknown, as is a name the element does not have.</summary>
    /// <param name="root">The element.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""{ "type": "Column", "orientation": 1 }""")]
    [Arguments("""{ "type": "Label", "bounds": 1 }""")]
    [Arguments("""{ "type": "Label", "colour": "red" }""")]
    public async Task UnknownProperty_IsReported(string root)
    {
        var outcome = await WideModel.Run(root);

        await Assert.That(outcome.Ids).Contains(Diagnostics.UnknownProperty.Id);
    }
}
