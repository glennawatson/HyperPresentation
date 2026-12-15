// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Binding;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that a layout's text follows the app's translation, as the language starts and as it changes.</summary>
public sealed class TranslatedTextsTests
{
    /// <summary>The language the samples start in.</summary>
    private const string English = "en";

    /// <summary>The language the samples change to.</summary>
    private const string French = "fr";

    /// <summary>The longest sample text.</summary>
    private const int LongestText = 6;

    /// <summary>The most texts in a sample list.</summary>
    private const int MostTexts = 5;

    /// <summary>The most changes of language in a sample.</summary>
    private const int MostChanges = 6;

    /// <summary>Verifies that one text shows its translation in the starting language and again after a change, and stops when ended.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Text_FollowsTheLanguage()
    {
        using var language = new Signal<string>();
        List<string> shown = [];
        var failures = 0;

        var following = TranslatedTexts.Follow("Save", Translator(language), shown.Add, _ => failures++);
        language.OnNext(French);
        following.Dispose();
        language.OnNext(English);

        await Assert.That(shown).IsEquivalentTo(["en:Save", "fr:Save"]);
        await Assert.That(failures).IsEqualTo(0);
    }

    /// <summary>
    /// Verifies that a list is shown whole once with its first translations, again for each text a change of language changes, and not for
    /// a translation that stays the same.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task List_ShowsWholeListsAsTheLanguageChanges()
    {
        using var language = new Signal<string>();
        List<string[]> shown = [];

        using var following = TranslatedTexts.Follow(["Day", "Week"], Translator(language), shown.Add, static _ => { });
        language.OnNext(French);
        language.OnNext(French);

        await Assert.That(shown.Count).IsEqualTo(1 + 1 + 1);
        await Assert.That(shown[0]).IsEquivalentTo(["en:Day", "en:Week"]);
        await Assert.That(shown[1]).IsEquivalentTo(["fr:Day", "en:Week"]);
        await Assert.That(shown[^1]).IsEquivalentTo(["fr:Day", "fr:Week"]);
    }

    /// <summary>
    /// Verifies that for any texts and any changes of language, every list shown has one entry per text, and the last list shown is each
    /// text in the last language.
    /// </summary>
    [Test]
    [Category("Fuzz")]
    public void AnyList_EndsInTheLastLanguage() =>
        Gen.Select(Gen.String[Gen.Char["ab:"], 0, LongestText].Array[0, MostTexts], Gen.String[Gen.Char["xyz"], 1, LongestText].Array[0, MostChanges]).Sample(static (texts, changes) =>
        {
            using var language = new Signal<string>();
            List<string[]> shown = [];
            using var following = TranslatedTexts.Follow(texts, Translator(language), shown.Add, static failure => throw failure);
            foreach (var change in changes)
            {
                language.OnNext(change);
            }

            var last = changes.Length > 0 ? changes[^1] : English;
            return shown.TrueForAll(list => list.Length == texts.Length) && shown[^1].SequenceEqual(texts.Select(text => $"{last}:{text}"));
        });

    /// <summary>Verifies that a translation that fails reaches the error handler for one text and for a list.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FailedTranslation_ReachesTheErrorHandler()
    {
        using var broken = new Signal<string>();
        List<Exception> failures = [];

        using var one = TranslatedTexts.Follow("Save", _ => broken, static _ => { }, failures.Add);
        using var list = TranslatedTexts.Follow(["Day"], _ => broken, static _ => { }, failures.Add);
        broken.OnError(new InvalidOperationException("No catalogue."));

        await Assert.That(failures.Count).IsEqualTo(1 + 1);
    }

    /// <summary>
    /// Verifies that a bound layout shows its written text through its translation, leaves bound text and a field's text alone, and keeps
    /// the written text until it is bound.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Layout_ShowsItsTextTranslatedOnceBound()
    {
        var view = new Layouts.TranslatedView();
        _ = view.Content;
        await Assert.That(view.Answer.Text).IsEqualTo("Answer");

        using var bindings = view.Bind(new("Ready?"));

        await Assert.That(view.Question.Text).IsEqualTo("Ready?");
        await Assert.That(view.Answer.Text).IsEqualTo("[Answer]");
        await Assert.That(view.Answer.ToolTip).IsEqualTo("[Sends the answer]");
        await Assert.That(view.Choice.Items).IsEquivalentTo(["[Yes]", "[No]"]);
        await Assert.That(view.Entry.Placeholder).IsEqualTo("[Your answer]");
        await Assert.That(view.Entry.Text).IsEqualTo("typed");
    }

    /// <summary>Verifies that each missing argument is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MissingArguments_AreRefused()
    {
        Func<string, IObservable<string>> translate = Signal.Return<string>;
        Action<string> one = static _ => { };
        Action<string[]> many = static _ => { };
        Action<Exception> onError = static _ => { };

        await Assert.That(() => TranslatedTexts.Follow((string)null!, translate, one, onError)).Throws<ArgumentNullException>();
        await Assert.That(() => TranslatedTexts.Follow("a", null!, one, onError)).Throws<ArgumentNullException>();
        await Assert.That(() => TranslatedTexts.Follow("a", translate, null!, onError)).Throws<ArgumentNullException>();
        await Assert.That(() => TranslatedTexts.Follow("a", translate, one, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => TranslatedTexts.Follow((string[])null!, translate, many, onError)).Throws<ArgumentNullException>();
        await Assert.That(() => TranslatedTexts.Follow(["a"], null!, many, onError)).Throws<ArgumentNullException>();
        await Assert.That(() => TranslatedTexts.Follow(["a"], translate, null!, onError)).Throws<ArgumentNullException>();
        await Assert.That(() => TranslatedTexts.Follow(["a"], translate, many, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Makes a translation that writes each text with the language's code in front, starting in English.</summary>
    /// <param name="language">The changes of language.</param>
    /// <returns>The translation.</returns>
    private static Func<string, IObservable<string>> Translator(IObservable<string> language) =>
        text => language.StartWith(English).Select(code => $"{code}:{text}");
}
