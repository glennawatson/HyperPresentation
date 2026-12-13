// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks that a layout's text people read goes through the translation its layout or project names, and that nothing else does.</summary>
public sealed class TranslateReaderTests
{
    /// <summary>The translation the samples name.</summary>
    private const string Translation = "Sample.Texts.Watch";

    /// <summary>The project property key that names a translation for every layout.</summary>
    private const string ProjectKey = "build_property.HyperPresentationTranslate";

    /// <summary>The helper the generated code follows translations with.</summary>
    private const string Follow = "global::HyperPresentation.Controls.Binding.TranslatedTexts.Follow(";

    /// <summary>A translation of the right shape, beside methods of the wrong shapes.</summary>
    private const string Texts = """
        namespace Sample;

        public static class Texts
        {
            public static System.IObservable<string> Watch(string text) => throw new System.NotSupportedException(text);

            public static string Once(string text) => text;

            public static System.IObservable<string> Count(int number) => throw new System.NotSupportedException();
        }
        """;

    /// <summary>The elements, with text people read and text they do not.</summary>
    private const string Root = """
        {
          "type": "Column",
          "children": [
            { "type": "Button", "text": "Save", "toolTip": "Keeps your changes" },
            { "type": "ComboBox", "items": [ "Day", "Week" ] },
            { "type": "SegmentedControl", "items": [] },
            { "type": "TextField", "name": "entry", "text": "typed", "placeholder": "Your name" },
            { "type": "Link", "text": "Help", "target": "https://example.com/help" },
            { "type": "Label", "text": "" }
          ]
        }
        """;

    /// <summary>Verifies that the layout's translation reaches each text people read, and leaves a field's text, an address and empty text as written.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LayoutTranslation_ReachesTextPeopleRead()
    {
        var outcome = await GeneratorRun.Run(Translated($"\"{Translation}\""), GeneratorRun.Model, Texts);

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
        var generated = outcome.Generated;
        await Assert.That(generated).Contains($"{Follow}\"Save\", global::Sample.Texts.Watch, value => ");
        await Assert.That(generated).Contains($"{Follow}\"Keeps your changes\"");
        await Assert.That(generated).Contains($"{Follow}new string[] {{ \"Day\", \"Week\", }}");
        await Assert.That(generated).Contains($"{Follow}\"Your name\"");
        await Assert.That(generated).Contains($"{Follow}\"Help\"");
        await Assert.That(generated).DoesNotContain($"{Follow}\"typed\"");
        await Assert.That(generated).DoesNotContain($"{Follow}\"https://example.com/help\"");
        await Assert.That(generated).DoesNotContain($"{Follow}\"\"");
        await Assert.That(generated).DoesNotContain($"{Follow}new string[] {{ }}");
    }

    /// <summary>Verifies that the project's translation reaches a layout that names none, and that a layout's empty one turns it off.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ProjectTranslation_ReachesLayoutsUnlessTurnedOff()
    {
        var project = new ProjectProperties(new() { [ProjectKey] = $" {Translation} " });

        var reached = await GeneratorRun.RunFiles([new LayoutText(GeneratorRun.LayoutPath, GeneratorRun.Layout(Root))], project, GeneratorRun.Model, Texts);
        var off = await GeneratorRun.RunFiles([new LayoutText(GeneratorRun.LayoutPath, Translated("\"\""))], project, GeneratorRun.Model, Texts);

        await Assert.That(reached.Ids).IsEmpty();
        await Assert.That(reached.Errors).IsEmpty();
        await Assert.That(reached.Generated).Contains($"{Follow}\"Save\", global::Sample.Texts.Watch");
        await Assert.That(off.Ids).IsEmpty();
        await Assert.That(off.Generated).DoesNotContain(Follow);
    }

    /// <summary>Verifies that an additional file that is not a layout is left alone beside a translated layout.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OtherAdditionalFile_IsLeftAlone()
    {
        var outcome = await GeneratorRun.RunFiles(
            [new LayoutText(GeneratorRun.LayoutPath, Translated($"\"{Translation}\"")), new LayoutText("/project/notes.txt", "{ not a layout")],
            GeneratorRun.Model,
            Texts);

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
    }

    /// <summary>Verifies that a layout without a view model keeps its text as written, since nothing binds it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LayoutWithoutViewModel_KeepsItsText()
    {
        const string layout = $$"""{ "class": "Sample.View", "translate": "{{Translation}}", "root": { "type": "Button", "text": "Save" } }""";

        var outcome = await GeneratorRun.Run(layout, GeneratorRun.Model, Texts);

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Generated).DoesNotContain(Follow);
    }

    /// <summary>Verifies that a translation that is not a method of the right shape is reported, from the layout or the project.</summary>
    /// <param name="translate">The layout's <c>translate</c> value, or empty to name it through the project.</param>
    /// <param name="project">The project's translation.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("1", "")]
    [Arguments("\"Sample.Nobody.Watch\"", "")]
    [Arguments("\"Watch\"", "")]
    [Arguments("\"Sample.Texts.Once\"", "")]
    [Arguments("\"Sample.Texts.Count\"", "")]
    [Arguments("", "Sample.Texts.Missing")]
    public async Task TranslateMistake_IsReported(string translate, string project)
    {
        var layout = translate.Length == 0 ? GeneratorRun.Layout(Root) : Translated(translate);
        var properties = new ProjectProperties(new() { [ProjectKey] = project });

        var outcome = await GeneratorRun.RunFiles([new LayoutText(GeneratorRun.LayoutPath, layout)], properties, GeneratorRun.Model, Texts);

        await Assert.That(outcome.Ids).IsEquivalentTo(["HUI005"]);
        await Assert.That(outcome.GeneratorProblems).IsEmpty();
        await Assert.That(outcome.Generated).DoesNotContain(Follow);
    }

    /// <summary>Makes a layout over the sample elements with a <c>translate</c> member.</summary>
    /// <param name="translate">The member's JSON value.</param>
    /// <returns>The layout.</returns>
    private static string Translated(string translate) =>
        $$"""{ "class": "Sample.View", "viewModel": "Sample.Model", "translate": {{translate}}, "root": {{Root}} }""";
}
