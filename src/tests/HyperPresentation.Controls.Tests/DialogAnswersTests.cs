// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that a dialog gives one answer and is gone by the time the answer is told.</summary>
public sealed class DialogAnswersTests
{
    /// <summary>The viewport's side.</summary>
    private const int Side = 400;

    /// <summary>Verifies that only the first answer is told, even when more follow while it is being told.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Show_SeveralAnswers_TellsTheFirst()
    {
        using var window = new FakeWindow(Side, Side);
        using var ui = Open(window);
        using var answers = new Signal<int>();
        var told = new List<int>();
        var ends = 0;
        var dialog = new Dialog();
        using var owned = new DrawnDialog(dialog, null);

        using var shown = DialogAnswers.Show(ui.Host, dialog, owned, answers).SubscribeSafe(
            answer =>
            {
                told.Add(answer);
                answers.OnNext(answer + 1);
            },
            static _ => { },
            () => ends++);
        answers.OnNext(1);
        answers.OnNext(1);

        await Assert.That(told).IsEquivalentTo([1]);
        await Assert.That(ends).IsEqualTo(1);
    }

    /// <summary>Verifies that the dialog is gone when its answer is told, so the next one can be shown from there.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Show_WhileAnswering_CanShowTheNextDialog()
    {
        using var window = new FakeWindow(Side, Side);
        using var ui = Open(window);
        using var answers = new Signal<int>();
        var dialog = new Dialog();
        using var next = new Dialog();
        using var owned = new DrawnDialog(dialog, null);
        var wasGone = false;

        using var shown = DialogAnswers.Show(ui.Host, dialog, owned, answers).SubscribeSafe(_ =>
        {
            wasGone = ui.Host.Dialog is null;
            ui.Host.PushDialog(next);
        });
        answers.OnNext(1);

        await Assert.That(wasGone).IsTrue();
        await Assert.That(ui.Host.Dialog).IsSameReferenceAs(next);
    }

    /// <summary>Verifies that unsubscribing takes the dialog down without an answer, and disposes what goes with it once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Unsubscribe_TakesTheDialogDownWithoutAnAnswer()
    {
        using var window = new FakeWindow(Side, Side);
        using var ui = Open(window);
        var told = new List<bool>();
        var dialog = new Dialog();
        using var controls = new CountingDisposable();
        var drawn = new DrawnDialog(dialog, controls);

        var shown = DialogAnswers.Show(ui.Host, dialog, drawn, dialog.Closed.Select(static _ => true)).SubscribeSafe(told.Add);
        var opened = ui.Host.Dialog;
        shown.Dispose();

        await Assert.That(opened).IsSameReferenceAs(dialog);
        await Assert.That(ui.Host.Dialog).IsNull();
        await Assert.That(told).IsEmpty();
        await Assert.That(controls.Disposals).IsEqualTo(1);
    }

    /// <summary>Verifies that a dialog that cannot be shown reports why and lets go of what it owns.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Show_ADialogThatIsPartOfATree_ReportsWhy()
    {
        using var window = new FakeWindow(Side, Side);
        using var ui = Open(window);
        using var column = new Column();
        var dialog = new Dialog();
        column.Add(dialog);
        using var answers = new Signal<int>();
        using var controls = new CountingDisposable();
        var failures = new List<Exception>();

        using var shown = DialogAnswers.Show(ui.Host, dialog, controls, answers).SubscribeSafe(static _ => { }, failures.Add);

        await Assert.That(failures).HasSingleItem();
        await Assert.That(controls.Disposals).IsEqualTo(1);
        await Assert.That(ui.Host.Dialog).IsNull();
    }

    /// <summary>Verifies that every part is needed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Show_WithoutAPart_Throws()
    {
        using var window = new FakeWindow(Side, Side);
        using var ui = Open(window);
        using var dialog = new Dialog();
        using var owned = new CountingDisposable();
        using var answers = new Signal<int>();

        await Assert.That(() => DialogAnswers.Show(null!, dialog, owned, answers)).Throws<ArgumentNullException>();
        await Assert.That(() => DialogAnswers.Show(ui.Host, null!, owned, answers)).Throws<ArgumentNullException>();
        await Assert.That(() => DialogAnswers.Show(ui.Host, dialog, null!, answers)).Throws<ArgumentNullException>();
        await Assert.That(() => DialogAnswers.Show<int>(ui.Host, dialog, owned, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Opens a window on an empty tree.</summary>
    /// <param name="window">The platform window.</param>
    /// <returns>The running window.</returns>
    private static UiWindow Open(FakeWindow window) => UiWindow.Attach(window, new Column(), new("Answers", Side, Side));
}
