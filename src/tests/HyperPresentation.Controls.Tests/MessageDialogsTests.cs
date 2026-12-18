// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that message boxes use the system's own where the window has one, and a drawn dialog otherwise.</summary>
public sealed class MessageDialogsTests
{
    /// <summary>The colour dialog's heading.</summary>
    private const string Highlight = "Highlight";

    /// <summary>The viewport's width.</summary>
    private const int Width = 640;

    /// <summary>The viewport's height.</summary>
    private const int Height = 400;

    /// <summary>Gets a question with three answers.</summary>
    private static MessageRequest SaveQuestion => new("Save changes?", "Your notes have changes that are not saved.", MessageKind.Question, MessageButtons.YesNoCancel);

    /// <summary>Verifies that a window with a system message box shows that one, and no dialog is drawn.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SystemBox_IsUsedWhenThereIsOne()
    {
        using var window = new FakeWindow(Width, Height) { SystemAnswer = MessageResult.No };
        using var ui = Open(window);
        var answers = new List<MessageResult>();

        using var shown = MessageDialogs.Show(ui, SaveQuestion).SubscribeSafe(answers.Add);

        await Assert.That(answers).IsEquivalentTo([MessageResult.No]);
        await Assert.That(window.SystemMessages.Count).IsEqualTo(1);
        await Assert.That(ui.Host.Dialog).IsNull();
    }

    /// <summary>Verifies that without a system message box a drawn dialog asks, and its button's answer is reported once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DrawnDialog_AnswersFromItsButtons()
    {
        using var window = new FakeWindow(Width, Height);
        using var ui = Open(window);
        var answers = new List<MessageResult>();

        using var shown = MessageDialogs.Show(ui, SaveQuestion).SubscribeSafe(answers.Add);
        var dialog = ui.Host.Dialog;
        var yes = Buttons(dialog!).First(static button => button.Text == "Yes");
        yes.Click();

        await Assert.That(Buttons(dialog!).Count).IsEqualTo(1 + 1 + 1);
        await Assert.That(answers).IsEquivalentTo([MessageResult.Yes]);
        await Assert.That(ui.Host.Dialog).IsNull();
    }

    /// <summary>Verifies that each subscription to one drawn message or colour question shows its own dialog and gets its own answer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DrawnDialog_AsksAgainForEachSubscription()
    {
        // Each subscription used to share one answered flag, so a question asked twice never answered the second time.
        using var window = new FakeWindow(Width, Height);
        using var ui = Open(window);
        var answers = new List<MessageResult>();
        var colors = new List<uint>();
        var ask = MessageDialogs.ShowDrawn(ui.Host, SaveQuestion);
        var pick = ColorDialogs.ShowDrawn(ui.Host, Highlight, 0);

        using (var first = ask.SubscribeSafe(answers.Add))
        {
            Buttons(ui.Host.Dialog!).First(static button => button.Text == "Yes").Click();
        }

        using (var second = ask.SubscribeSafe(answers.Add))
        {
            Buttons(ui.Host.Dialog!).First(static button => button.Text == "No").Click();
        }

        for (var round = 0; round < 1 + 1; round++)
        {
            using var shown = pick.SubscribeSafe(colors.Add);
            Buttons(ui.Host.Dialog!).First(static button => button.Text == "OK").Click();
        }

        await Assert.That(answers).IsEquivalentTo([MessageResult.Yes, MessageResult.No]);
        await Assert.That(colors.Count).IsEqualTo(1 + 1);
    }

    /// <summary>Verifies that a colour dialog given no title opens with no heading and still answers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DrawnColorDialog_WithoutATitle_Answers()
    {
        using var window = new FakeWindow(Width, Height);
        using var ui = Open(window);
        var colors = new List<uint>();

        using (ColorDialogs.ShowDrawn(ui.Host, null!, ColorPicker.CalmColors[0]).SubscribeSafe(colors.Add))
        {
            await Assert.That(ui.Host.Dialog).IsNotNull();
            Buttons(ui.Host.Dialog!).First(static button => button.Text == "OK").Click();
        }

        await Assert.That(colors).IsEquivalentTo([ColorPicker.CalmColors[0]]);
    }

    /// <summary>Verifies that Escape on a drawn dialog answers Cancel, and the default button is Yes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DrawnDialog_EscapeCancels()
    {
        using var window = new FakeWindow(Width, Height);
        using var ui = Open(window);
        var answers = new List<MessageResult>();

        using var shown = MessageDialogs.Show(ui, SaveQuestion).SubscribeSafe(answers.Add);
        List<string> defaults = [.. Buttons(ui.Host.Dialog!).Where(static button => button.IsDefault).Select(static button => button.Text)];
        window.Raise(new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Escape, 0));

        await Assert.That(defaults).IsEquivalentTo(["Yes"]);
        await Assert.That(answers).IsEquivalentTo([MessageResult.Cancel]);
    }

    /// <summary>Verifies every button set of a drawn dialog gives its answers, and a dialog dropped before it is answered reports nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DrawnDialog_EveryButtonSetAnswers()
    {
        using var window = new FakeWindow(Width, Height);
        using var ui = Open(window);
        var answers = new List<MessageResult>();
        var dropped = new List<MessageResult>();

        foreach (var round in new ButtonRound[] { new(MessageButtons.Ok, "OK"), new(MessageButtons.OkCancel, "Cancel"), new(MessageButtons.YesNo, "No"), new(MessageButtons.OkCancel, "OK") })
        {
            using var shown = MessageDialogs.Show(ui, SaveQuestion with { Buttons = round.Buttons }).SubscribeSafe(answers.Add);
            Buttons(ui.Host.Dialog!).First(button => button.Text == round.Title).Click();
        }

        using (MessageDialogs.Show(ui, SaveQuestion).SubscribeSafe(dropped.Add))
        {
            await Assert.That(ui.Host.Dialog).IsNotNull();
        }

        await Assert.That(answers).IsEquivalentTo([MessageResult.Ok, MessageResult.Cancel, MessageResult.No, MessageResult.Ok]);
        await Assert.That(dropped).IsEmpty();
    }

    /// <summary>Verifies that the system colour chooser is used where there is one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ColorChooser_UsesTheSystemOne()
    {
        using var window = new FakeWindow(Width, Height) { SystemColor = ColorPicker.CalmColors[1] };
        using var ui = Open(window);
        var colors = new List<uint>();

        using var shown = ColorDialogs.Show(ui, Highlight, ColorPicker.CalmColors[0]).SubscribeSafe(colors.Add);

        await Assert.That(colors).IsEquivalentTo([ColorPicker.CalmColors[1]]);
        await Assert.That(ui.Host.Dialog).IsNull();
    }

    /// <summary>Verifies that the drawn colour dialog gives the swatch chosen on OK, and nothing on Cancel.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ColorChooser_DrawnGivesTheSwatchOrNothing()
    {
        using var window = new FakeWindow(Width, Height);
        using var ui = Open(window);
        var colors = new List<uint>();
        var ended = 0;

        using (ColorDialogs.Show(ui, Highlight, ColorPicker.CalmColors[0]).SubscribeSafe(colors.Add, static _ => { }, () => ended++))
        {
            var dialog = ui.Host.Dialog!;
            dialog.Children.OfType<ColorPicker>().Single().Choose(1 + 1);
            Buttons(dialog).Single(static button => button.IsDefault).Click();
        }

        using (ColorDialogs.Show(ui, Highlight, ColorPicker.CalmColors[0]).SubscribeSafe(colors.Add, static _ => { }, () => ended++))
        {
            Buttons(ui.Host.Dialog!).Single(static button => !button.IsDefault).Click();
        }

        await Assert.That(colors).IsEquivalentTo([ColorPicker.CalmColors[1 + 1]]);
        await Assert.That(ended).IsEqualTo(1 + 1);
    }

    /// <summary>Verifies that closing without a choice answers Cancel where there is one, else No, else OK.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dismissal_AnswersTheSafeChoice()
    {
        await Assert.That(SaveQuestion.Dismissed).IsEqualTo(MessageResult.Cancel);
        await Assert.That((SaveQuestion with { Buttons = MessageButtons.YesNo }).Dismissed).IsEqualTo(MessageResult.No);
        await Assert.That((SaveQuestion with { Buttons = MessageButtons.Ok }).Dismissed).IsEqualTo(MessageResult.Ok);
    }

    /// <summary>Gets a dialog's buttons.</summary>
    /// <param name="dialog">The dialog.</param>
    /// <returns>The buttons.</returns>
    private static List<Button> Buttons(Dialog dialog) =>
        [.. dialog.Children.OfType<DialogButtons>().SelectMany(static row => row.Children).OfType<Button>()];

    /// <summary>Opens a window on an empty column.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The running window.</returns>
    private static UiWindow Open(FakeWindow window)
    {
        var ui = UiWindow.Attach(window, new Column(), new("Messages", 0, 0));
        window.Raise(new(WindowEventKind.Exposed, 0, 0, 0, 0));
        return ui;
    }
}
