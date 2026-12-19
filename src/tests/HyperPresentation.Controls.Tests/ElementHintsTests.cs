// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that the hints an app gives an element reach screen readers, and what they are told when it gives none.</summary>
public sealed class ElementHintsTests
{
    /// <summary>The viewport's side.</summary>
    private const int Side = 400;

    /// <summary>The heading level given in the tests.</summary>
    private const int Level = 3;

    /// <summary>A tool tip.</summary>
    private const string Tip = "Save the file";

    /// <summary>A hint.</summary>
    private const string Hint = "Writes the file to its folder";

    /// <summary>Verifies every kind of element takes every hint, so no control is left without them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryElement_TakesAName()
    {
        List<string> missed = [];
        var kinds = typeof(IElement).Assembly.GetExportedTypes()
            .Where(static type => type is { IsClass: true, IsAbstract: false } && type.IsAssignableTo(typeof(IElement)) && type.GetConstructor(Type.EmptyTypes) is not null)
            .ToArray();
        foreach (var kind in kinds)
        {
            using var element = (IElement)Activator.CreateInstance(kind)!;
            element.AccessibleName = Tip;
            element.AccessibleDescription = Hint;
            element.AccessibleHint = Hint;
            using var frame = new CpuFrame(Side, Side);
            using var host = HostInput.Laid(frame, Holding(element), Side, Side);
            using var tree = ElementAccessibility.Attach(host);
            var node = tree.Get(tree.IdOf(element));
            if (node is not { Name: Tip, Hint: Hint, Description: Hint })
            {
                missed.Add(kind.Name);
            }
        }

        await Assert.That(kinds).IsNotEmpty();
        await Assert.That(missed).IsEmpty();
    }

    /// <summary>Verifies the app's name and description take the place of the element's own, and the hint and identifier go with them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Hints_TakeThePlaceOfTheElementsOwnWords()
    {
        var save = new Button { Name = "save", Text = "Save", ToolTip = Tip };
        using var frame = new CpuFrame(Side, Side);
        using var host = HostInput.Laid(frame, Holding(save), Side, Side);
        using var tree = ElementAccessibility.Attach(host);
        var before = NodeOf(tree, save);

        save.AccessibleName = "Save report";
        save.AccessibleDescription = "The report of this month";
        save.AccessibleHint = Hint;
        var after = NodeOf(tree, save);

        await Assert.That(before.Name).IsEqualTo("Save");
        await Assert.That(before.Description).IsEqualTo(Tip);
        await Assert.That(before.Hint).IsEmpty();
        await Assert.That(before.Identifier).IsEqualTo("save");
        await Assert.That(after.Name).IsEqualTo("Save report");
        await Assert.That(after.Description).IsEqualTo("The report of this month");
        await Assert.That(after.Hint).IsEqualTo(Hint);
    }

    /// <summary>Verifies a field says what is wrong with it before what the app says about it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Field_SaysItsErrorFirst()
    {
        var page = new TextField { Error = "Type a number.", AccessibleDescription = "The page to go to." };
        using var frame = new CpuFrame(Side, Side);
        using var host = HostInput.Laid(frame, Holding(page), Side, Side);
        using var tree = ElementAccessibility.Attach(host);

        await Assert.That(NodeOf(tree, page).Description).IsEqualTo("Type a number. The page to go to.");
    }

    /// <summary>Verifies text with a level is a heading, and a panel with a landmark is one, while neither changes what a button is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LevelsAndLandmarks_SetTheRole()
    {
        var title = new Label { Text = "Pages", AccessibleHeadingLevel = Level };
        var pages = new Column { AccessibleLandmark = AccessibleLandmark.Navigation, AccessibleName = "Pages" };
        var press = new Button { Text = "Go", AccessibleHeadingLevel = Level, AccessibleLandmark = AccessibleLandmark.Main };
        using var frame = new CpuFrame(Side, Side);
        using var host = HostInput.Laid(frame, Holding(title, pages, press), Side, Side);
        using var tree = ElementAccessibility.Attach(host);

        await Assert.That(NodeOf(tree, title).Role).IsEqualTo(AccessibleRole.Heading);
        await Assert.That(NodeOf(tree, title).HeadingLevel).IsEqualTo(Level);
        await Assert.That(NodeOf(tree, pages).Role).IsEqualTo(AccessibleRole.Landmark);
        await Assert.That(NodeOf(tree, pages).LandmarkType).IsEqualTo("navigation");
        await Assert.That(NodeOf(tree, press).Role).IsEqualTo(AccessibleRole.Button);
        await Assert.That(NodeOf(tree, press).HeadingLevel).IsEqualTo(0);
    }

    /// <summary>Verifies each landmark has the word the platforms share for it.</summary>
    /// <param name="landmark">The landmark.</param>
    /// <param name="word">The word.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(AccessibleLandmark.None, "")]
    [Arguments(AccessibleLandmark.Main, "main")]
    [Arguments(AccessibleLandmark.Navigation, "navigation")]
    [Arguments(AccessibleLandmark.Search, "search")]
    [Arguments(AccessibleLandmark.Form, "form")]
    [Arguments(AccessibleLandmark.Region, "region")]
    public async Task Landmark_HasItsWord(AccessibleLandmark landmark, string word)
    {
        using var panel = new Column { AccessibleLandmark = landmark };

        await Assert.That(ElementHints.LandmarkOf(panel)).IsEqualTo(word);
    }

    /// <summary>Verifies a decoration is left out and a point on it finds its panel, but a panel with a button in it is never left out.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Decoration_IsLeftOutUnlessTheKeyboardReachesIntoIt()
    {
        var flourish = new Label { Text = "***", IsDecorative = true };
        var holder = new Column { IsDecorative = true };
        holder.Add(new Button { Text = "Go" });
        var content = Holding(flourish, holder);
        using var frame = new CpuFrame(Side, Side);
        using var host = HostInput.Laid(frame, content, Side, Side);
        using var tree = ElementAccessibility.Attach(host);
        var children = NodeOf(tree, content).Children;

        await Assert.That(children).IsEquivalentTo([tree.IdOf(holder)]);
        await Assert.That(ElementHints.Seen(flourish)).IsSameReferenceAs(content);
        await Assert.That(ElementHints.Seen(holder)).IsSameReferenceAs(holder);
    }

    /// <summary>Verifies a field and the label before it point at each other, until the app names the field itself.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Label_AndWhatItNames_PointAtEachOther()
    {
        var label = new Label { Text = "Folder" };
        var field = new TextField();
        using var frame = new CpuFrame(Side, Side);
        using var host = HostInput.Laid(frame, Holding(label, field), Side, Side);
        using var tree = ElementAccessibility.Attach(host);

        await Assert.That(NodeOf(tree, field).LabelledBy).IsEqualTo(tree.IdOf(label));
        await Assert.That(NodeOf(tree, label).LabelFor).IsEqualTo(tree.IdOf(field));

        field.AccessibleName = "Where to save";

        await Assert.That(NodeOf(tree, field).LabelledBy).IsEqualTo(-1);
        await Assert.That(NodeOf(tree, label).LabelFor).IsEqualTo(-1);
    }

    /// <summary>Verifies a menu item tells its access key, the keys that reach it and its shortcut.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MenuItem_TellsItsKeys()
    {
        var save = new MenuItem { Text = "_Save", ShortcutKey = Key.S, ShortcutModifiers = KeyModifiers.Control };
        var plain = new MenuItem { Text = "About" };
        var line = new MenuItem { IsSeparator = true };
        var file = new MenuItem { Text = "_File" };
        file.Add(save);
        file.Add(line);
        file.Add(plain);
        var bar = new MenuBar();
        bar.Add(file);
        using var frame = new CpuFrame(Side, Side);
        using var host = HostInput.Laid(frame, Holding(bar), Side, Side);

        await Assert.That(ElementHints.KeysOf(host, save)).IsEqualTo(new("S", "Alt+F:S", "Ctrl+S"));
        await Assert.That(ElementHints.KeysOf(host, file)).IsEqualTo(new("F", "Alt+F", string.Empty));
        await Assert.That(ElementHints.KeysOf(host, plain).IsEmpty).IsTrue();
        await Assert.That(ElementHints.KeysOf(host, line).IsEmpty).IsTrue();
        await Assert.That(ElementHints.KeysOf(host, bar).IsEmpty).IsTrue();
    }

    /// <summary>Verifies new words are spoken in an element that asks for it, and in no other.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Changes_AreAnnouncedWhereAsked()
    {
        var count = new Label { Text = "1 result", AnnouncesChanges = true };
        var quiet = new Label { Text = "1 page" };
        using var frame = new CpuFrame(Side, Side);
        using var host = HostInput.Laid(frame, Holding(count, quiet), Side, Side);
        using var tree = ElementAccessibility.Attach(host);
        List<string> said = [];
        using var watch = tree.Changes.SubscribeSafe(
            change =>
            {
                if (change is { Kind: AccessibleChangeKind.Announcement, Message: { } message })
                {
                    said.Add(message);
                }
            });

        count.Text = "2 results";
        quiet.Text = "2 pages";
        HostInput.Paint(frame, host);

        await Assert.That(said).IsEquivalentTo(["2 results"]);
    }

    /// <summary>Puts elements in a column.</summary>
    /// <param name="elements">The elements.</param>
    /// <returns>The column.</returns>
    private static Column Holding(params ReadOnlySpan<IElement> elements)
    {
        var column = new Column();
        foreach (var element in elements)
        {
            column.Add(element);
        }

        return column;
    }

    /// <summary>Gets what readers are told of an element now.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="element">The element.</param>
    /// <returns>The node.</returns>
    private static AccessibleNode NodeOf(ElementAccessibility tree, IElement element) => tree.Get(tree.IdOf(element))!;
}
