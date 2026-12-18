// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using ReactiveUI.Primitives;
using static HyperPresentation.Controls.Tests.HostInput;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a text field tells screen readers calmly when it keeps part of an edit out: once for each run of refused edits.</summary>
public sealed class TextInputRefusalAnnouncementTests
{
    /// <summary>The viewport's width.</summary>
    private const int Width = 320;

    /// <summary>The viewport's height.</summary>
    private const int Height = 120;

    /// <summary>The words for a digits-only field.</summary>
    private const string OnlyDigits = "Only digits are allowed.";

    /// <summary>Verifies a run of refused keys is spoken once, and a key that is taken starts a new run, so a paste that is kept in part says what it dropped.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RefusedKeys_AreSpokenOncePerRun()
    {
        using var frame = new CpuFrame(Width, Height);
        var field = new TextField { CharacterSet = TextCharacterSet.Digits };
        using var host = InColumn(frame, field, Width, Height);
        using var readers = ElementAccessibility.Attach(host);
        var spoken = new List<string>();
        using var watch = readers.Changes.SubscribeSafe(change => Note(spoken, change));

        ElementTextInput.Insert(field, new('a'));
        ElementTextInput.Insert(field, new('b'));
        ElementTextInput.Paste(field, "cd");
        var firstRun = spoken.Count;
        ElementTextInput.Insert(field, new('5'));
        ElementTextInput.Insert(field, new('x'));
        ElementTextInput.Paste(field, "7y");

        await Assert.That(firstRun).IsEqualTo(1);
        await Assert.That(spoken).IsEquivalentTo([OnlyDigits, OnlyDigits, OnlyDigits]);
        await Assert.That(field.Text).IsEqualTo("57");
    }

    /// <summary>Verifies the host's own words are spoken, and each cause has plain words.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Words_CanBeSetByTheHost_AndHaveADefaultForEachCause()
    {
        const int Limit = 1;
        using var frame = new CpuFrame(Width, Height);
        var field = new TextField { MaxLength = Limit, EditHandler = static (in edit) => edit.Inserted.SequenceEqual("!") ? TextEditVerdict.Refuse : TextEditVerdict.Accept };
        using var host = InColumn(frame, field, Width, Height);
        using var readers = ElementAccessibility.Attach(host);
        var spoken = new List<string>();
        using var watch = readers.Changes.SubscribeSafe(change => Note(spoken, change));

        field.MaxLength = Limit + Limit;
        ElementTextInput.Insert(field, new('a'));
        ElementTextInput.Insert(field, new('!'));
        field.MaxLength = Limit;
        _ = ElementTextInput.Key(field, Key.Back);
        ElementTextInput.Insert(field, new('b'));
        ElementTextInput.Insert(field, new('c'));
        ElementTextInput.Insert(field, new('d'));
        field.RefusalMessage = "Das ist zu lang";
        _ = ElementTextInput.Key(field, Key.Back);
        ElementTextInput.Insert(field, new('e'));
        ElementTextInput.Insert(field, new('f'));

        await Assert.That(spoken).IsEquivalentTo(["That change is not allowed.", "The text is at its longest.", "Das ist zu lang"]);
    }

    /// <summary>Verifies a refusal in a field no screen reader is attached to says nothing and does no harm.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Refusal_WithNoReader_SaysNothing()
    {
        var field = new TextField { CharacterSet = TextCharacterSet.Digits };

        ElementTextInput.Insert(field, new('a'));
        field.Refuse(TextRefusal.Character);

        await Assert.That(field.Text).IsEqualTo(string.Empty);
    }

    /// <summary>Verifies a refusal in a field in a window that has no screen reader says nothing and does no harm.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Refusal_InAWindowWithNoReader_SaysNothing()
    {
        using var field = new TextField { CharacterSet = TextCharacterSet.Digits };
        using var driver = new ElementDriver(field, Width, Height);

        ElementTextInput.Insert(field, new('a'));
        field.Refuse(TextRefusal.Character);

        using (Assert.Multiple())
        {
            await Assert.That(driver.Host.Reader).IsNull();
            await Assert.That(field.Text).IsEqualTo(string.Empty);
        }
    }

    /// <summary>Keeps the words of an announcement.</summary>
    /// <param name="spoken">Where the words are kept.</param>
    /// <param name="change">The change.</param>
    private static void Note(List<string> spoken, AccessibleChange change)
    {
        if (change.Kind == AccessibleChangeKind.Announcement)
        {
            spoken.Add(change.Message ?? string.Empty);
        }
    }
}
