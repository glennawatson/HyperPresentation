// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Platform.MacOS.Tests;

/// <summary>Checks the state behind a Mac window's text input client.</summary>
public sealed class CocoaTextComposerTests
{
    /// <summary>The longest text and run of calls.</summary>
    private const int Longest = 8;

    /// <summary>The number of kinds of call.</summary>
    private const int Calls = 3;

    /// <summary>The control's text.</summary>
    private const string Told = "abcdef";

    /// <summary>Where the control's selection starts.</summary>
    private const int From = 2;

    /// <summary>Where it ends.</summary>
    private const int To = 4;

    /// <summary>A place past the text.</summary>
    private const int Outside = 100;

    /// <summary>The input method reads the control's selection and text, and a replacement range selects what it replaces.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ControlText_IsReadAndReplaced()
    {
        List<SurroundingSelection> chosen = [];
        using var typed = new Signal<TypedCharacter>();
        using var selections = new Signal<SurroundingSelection>();
        using var composer = new CocoaTextComposer(typed, selections);
        using var watch = selections.SubscribeSafe(chosen.Add);
        var untold = composer.SelectedRange;
        var nothing = composer.Substring(new(0, 1), out var none);
        composer.Control = new(default, TextContentPurpose.Normal, TextContentHints.None) { SurroundingText = Told, SurroundingCursor = To, SurroundingAnchor = From };

        var selected = composer.SelectedRange;
        var read = composer.Substring(new(From, Outside), out var given);
        var past = composer.Substring(new(Outside, 1), out _);
        composer.Mark("xy", new(1, 0));
        var marked = composer.MarkedRange;
        var within = composer.SelectedRange;
        composer.Insert("z", new(0, 1));
        composer.Insert("z", new(Outside, 1));
        composer.Insert("z", new(0, Outside));
        composer.Insert("q", new(0, From));

        await Assert.That(untold).IsEqualTo(new(0, 0));
        await Assert.That(nothing).IsNull();
        await Assert.That(none).IsEqualTo(CocoaRange.None);
        await Assert.That(selected).IsEqualTo(new(From, To - From));
        await Assert.That(read).IsEqualTo(Told[From..]);
        await Assert.That(given).IsEqualTo(new(From, To));
        await Assert.That(past).IsNull();
        await Assert.That(marked).IsEqualTo(new(From, From));
        await Assert.That(within).IsEqualTo(new(From + 1, 0));
        await Assert.That(chosen.Single()).IsEqualTo(new(0, From));
    }

    /// <summary>Verifies marked text is published with its selection, and committing ends it and types the text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Insert_AfterMarkedText_EndsItAndTypes()
    {
        List<TypedCharacter> typed = [];
        List<TextComposition> compositions = [];
        using var characters = new Signal<TypedCharacter>();
        using var selections = new Signal<SurroundingSelection>();
        using var composer = new CocoaTextComposer(characters, selections);
        using var watchTyped = characters.SubscribeSafe(typed.Add);
        using var watch = composer.Compositions.SubscribeSafe(compositions.Add);

        composer.Mark("ni", new(1, Longest));
        var marked = composer.MarkedRange;
        composer.Insert("你");

        await Assert.That(marked).IsEqualTo(new(0, 1 + 1));
        await Assert.That(composer.MarkedRange).IsEqualTo(CocoaRange.None);
        await Assert.That(compositions.Count).IsEqualTo(1 + 1);
        await Assert.That(compositions[0]).IsEqualTo(new("ni", 1, 1 + 1));
        await Assert.That(compositions[1].Text).IsEmpty();
        await Assert.That(typed.Single()).IsEqualTo(new(new('你'), KeyModifiers.None));
    }

    /// <summary>Verifies a failure kept is thrown once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ThrowKeptFailure_ThrowsOnce()
    {
        using var characters = new Signal<TypedCharacter>();
        using var selections = new Signal<SurroundingSelection>();
        using var composer = new CocoaTextComposer(characters, selections);
        composer.Fail(new InvalidOperationException("boom"));

        await Assert.That(composer.ThrowKeptFailure).Throws<InvalidOperationException>();
        await Assert.That(composer.ThrowKeptFailure).ThrowsNothing();
    }

    /// <summary>Verifies any run of calls publishes selections inside the text, and ending leaves nothing marked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRunOfCalls_KeepsSelectionsInsideTheText()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, Calls - 1], Gen.String[0, Longest], Gen.ULong, Gen.ULong).Array[0, Longest].Sample(
            steps =>
            {
                checkedCases++;
                List<TextComposition> compositions = [];
                using var characters = new Signal<TypedCharacter>();
                using var selections = new Signal<SurroundingSelection>();
                using var composer = new CocoaTextComposer(characters, selections);
                using var watch = composer.Compositions.SubscribeSafe(compositions.Add);
                foreach (var (call, text, location, length) in steps)
                {
                    if (call == 0)
                    {
                        composer.Mark(text, new(location, length));
                        continue;
                    }

                    if (call == 1)
                    {
                        composer.Insert(text);
                        continue;
                    }

                    composer.Unmark();
                }

                composer.Unmark();
                return !composer.HasMarkedText && compositions.TrueForAll(static c =>
                    c.Text.Length == 0 || (c.CursorStart >= 0 && c.CursorStart <= c.CursorEnd && c.CursorEnd <= c.Text.Length));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }
}
