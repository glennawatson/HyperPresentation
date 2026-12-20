// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using HyperPresentation.Controls.Generator;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Analyzers.Tests;

/// <summary>Checks which additional files the generator reads, and that two layouts cannot build one class.</summary>
public sealed class LayoutGeneratorTests
{
    /// <summary>A sound layout.</summary>
    private const string Sound = """{ "class": "Sample.View", "root": { "type": "Label" } }""";

    /// <summary>Verifies that with no additional files nothing is written and nothing is reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NoFiles_WritesNothing()
    {
        var outcome = await AnalyzerRun.RunFiles([], WideModel.Source);

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Generated).DoesNotContain("class View");
    }

    /// <summary>Verifies that files that are not layouts are left alone, and a layout whose text cannot be read is reported as broken JSON.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OtherFiles_AreIgnoredAndUnreadableLayoutsAreReported()
    {
        var other = await AnalyzerRun.RunFiles([new LayoutText("/project/notes.txt", "not json")], WideModel.Source);
        var unreadable = await AnalyzerRun.RunFiles([new UnreadableText("/project/Views/View.ui.json")], WideModel.Source);

        await Assert.That(other.Ids).IsEmpty();
        await Assert.That(unreadable.Ids).Contains(Diagnostics.InvalidJson.Id);
    }

    /// <summary>Verifies that a second layout building the same class is reported and not written.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TwoLayoutsForOneClass_ReportsTheSecond()
    {
        ImmutableArray<AdditionalText> files = [new LayoutText("/project/A.ui.json", Sound), new LayoutText("/project/B.ui.json", Sound)];

        var outcome = await AnalyzerRun.RunFiles(files, WideModel.Source);

        await Assert.That(outcome.Ids).IsEquivalentTo([Diagnostics.DuplicateClass.Id]);
    }
}
