// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>
/// Checks text that is half of a character, as cutting an escaped emoji leaves behind: the fuzzer's changes pass it over and
/// the generator reports it rather than failing.
/// </summary>
public sealed class LoneSurrogateTests
{
    /// <summary>The number that makes a change pick the first object and member.</summary>
    private const int First = 0;

    /// <summary>Verifies the change that once threw leaves a layout with half a character as it was.</summary>
    /// <param name="text">The layout's text.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""{ "class": "Sample.View", "root": { "type": "Label", "text": "\uDE00" } }""")]
    [Arguments("""{ "class": "Sample.View", "root": { "type": "Label", "\uDE00": 1 } }""")]
    [Arguments("""{ "class": "Sample.View", "root": { "type": "Label", "text": "\uD83D" } }""")]
    public async Task ChangingALayout_WithHalfACharacter_LeavesItAsItWas(string text)
    {
        var seeds = LayoutSeeds.Load();
        var seed = seeds.Seeds[First] with { Files = [new("/project/Views/View.ui.json", text)] };

        var changed = LayoutMutator.Apply(seed, [new(MutationKind.Add, First, 1, First, First)], seeds);

        await Assert.That(changed.Files[First].Text).IsEqualTo(text);
    }

    /// <summary>Verifies half a character in a value or a name is reported and nothing throws.</summary>
    /// <param name="root">The root element.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""{ "type": "Label", "text": "\uDE00" }""")]
    [Arguments("""{ "type": "Label", "\uDE00": 1 }""")]
    [Arguments("""{ "type": "\uDE00" }""")]
    [Arguments("""{ "type": "Label", "name": "\uDE00" }""")]
    [Arguments("""{ "type": "Label", "text": { "bind": "\uDE00" } }""")]
    public async Task HalfACharacter_IsReported(string root)
    {
        var outcome = await GeneratorRun.Run(GeneratorRun.Layout(root), GeneratorRun.Model);

        await Assert.That(outcome.GeneratorProblems).IsEmpty();
        await Assert.That(outcome.Ids).IsEquivalentTo(["HUI001"]);
    }
}
