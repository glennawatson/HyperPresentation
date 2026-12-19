// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Collections.Specialized;
using HyperPresentation.Controls.Binding;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Controls.Tests.Layouts;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks how the binding runtime handles failures and unusual input: failing commands, views and reads, and changes that do not say where.</summary>
public sealed class BindingRuntimeTests
{
    /// <summary>The text of a label view.</summary>
    private const string Shown = "shown";

    /// <summary>The title a test sets.</summary>
    private const string Second = "Second";

    /// <summary>The width of a test window.</summary>
    private const int Width = 400;

    /// <summary>The height of a test window.</summary>
    private const int Height = 300;

    /// <summary>A place past the end of the items.</summary>
    private const int Past = 9;

    /// <summary>The answers of the clipboard test, in order: copied and pasted with no clipboard, then none copied, copied, pasted and pasted outside a window.</summary>
    private static readonly object?[] ClipboardAnswers = [false, null, false, true, Shown, null];

    /// <summary>The full screen states a window is asked for when it is turned on once.</summary>
    private static readonly bool[] OnOnce = [true];

    /// <summary>The full screen states a window is asked for when it is turned on and off.</summary>
    private static readonly bool[] OnThenOff = [true, false];

    /// <summary>A chooser request to open one file.</summary>
    private static readonly FilePickerRequest Open = new(string.Empty, null, false, false, "Open");

    /// <summary>Verifies that a command that fails to answer or to run disables the element and reports the failure.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FaultyCommand_IsReportedAndDisables()
    {
        using var button = new Button();
        var failures = new List<Exception>();
        using var link = new CommandLink(button, failures.Add);
        var command = new FaultyCommand();

        link.Follow(command);
        var enabled = button.IsEnabled;
        link.Run(null);
        var afterRun = failures.Count;
        command.FailsToAnswer = true;
        link.Refresh();

        await Assert.That(enabled).IsTrue();
        await Assert.That(afterRun).IsEqualTo(1);
        await Assert.That(button.IsEnabled).IsFalse();
        await Assert.That(failures.Count).IsEqualTo(afterRun + 1);
    }

    /// <summary>Verifies that with no command a button and a menu item are disabled but the title of a submenu keeps the state its layout gives it, and a command that comes or goes decides.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NoCommand_DisablesAllButTheTitlesOfSubmenus()
    {
        using var button = new Button();
        using var item = new MenuItem { IsEnabled = true };
        using var submenu = new MenuItem { IsEnabled = true };
        submenu.Add(new MenuItem());
        using var buttonLink = new CommandLink(button, static _ => { });
        using var itemLink = new CommandLink(item, static _ => { });
        using var submenuLink = new CommandLink(submenu, static _ => { });

        buttonLink.Follow(null);
        itemLink.Follow(null);
        submenuLink.Follow(null);
        var states = new[] { button.IsEnabled, item.IsEnabled, submenu.IsEnabled };
        var command = new FaultyCommand();
        itemLink.Follow(command);
        var followed = item.IsEnabled;
        itemLink.Follow(null);

        await Assert.That(states).IsEquivalentTo([false, false, true], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(followed).IsTrue();
        await Assert.That(item.IsEnabled).IsFalse();
    }

    /// <summary>Verifies that a content view that fails to build is reported and shows nothing, and the slot shows its root otherwise.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ContentView_FailingViewIsReported()
    {
        using var panel = new Column();
        var failures = new List<Exception>();
        using var slot = new ContentViewSlot<string>(panel, static model => model == "bad" ? throw new InvalidOperationException(model) : Label(model), failures.Add);

        slot.Show("bad");
        var empty = panel.Children.Count;
        var noRoot = slot.Root;
        slot.Show("good");

        await Assert.That(empty).IsEqualTo(0);
        await Assert.That(noRoot).IsNull();
        await Assert.That(failures.Count).IsEqualTo(1);
        await Assert.That(slot.Root).IsSameReferenceAs(panel.Children[0]);
    }

    /// <summary>Verifies that a dialog over an element in no window, or whose view fails to build, reports an error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dialog_WithoutWindowOrViewFails()
    {
        using var alone = new Column();
        using var window = new Column();
        using var driver = new ElementDriver(window);
        var errors = new List<Exception>();

        using var orphan = DialogViews.Show(alone, static () => Label(Shown)).SubscribeSafe(static _ => { }, errors.Add);
        using var broken = DialogViews.Show(window, static () => throw new InvalidOperationException("No view.")).SubscribeSafe(static _ => { }, errors.Add);

        await Assert.That(errors.Count).IsEqualTo(1 + 1);
        await Assert.That(errors[0]).IsTypeOf<InvalidOperationException>();
        await Assert.That(driver.Host.Dialog).IsNull();
    }

    /// <summary>Verifies that a view whose top element is not a dialog is framed in one, which is removed and disposed with the view.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dialog_FramesAPlainView()
    {
        using var window = new Column();
        using var driver = new ElementDriver(window);
        var view = Label(Shown);
        var answers = new List<bool>();

        var shown = DialogViews.Show(window, () => view).SubscribeSafe(answers.Add);
        var frame = driver.Host.Dialog;
        var held = frame?.Children.Contains(view.Root) ?? false;
        shown.Dispose();

        await Assert.That(frame).IsNotNull();
        await Assert.That(held).IsTrue();
        await Assert.That(view.Root.Parent).IsNull();
        await Assert.That(driver.Host.Dialog).IsNull();
        await Assert.That(answers).IsEmpty();
    }

    /// <summary>Verifies that a file chooser over an element in no window fails, and one in a window asks the system chooser.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FileChooser_UsesTheWindowsSystemChooser()
    {
        using var alone = new Column();
        var errors = new List<Exception>();
        using var window = new FakeWindow(Width, Height) { HasSystemFilePicker = true };
        window.SystemPaths.Add("/docs/a.pdf");
        using var content = new Column();
        using var ui = UiWindow.Attach(window, content, new("Files", 0, 0));
        var chosen = new List<string[]>();

        using var orphan = FileDialogViews.Show(alone, Open).SubscribeSafe(static _ => { }, errors.Add);
        using var asked = FileDialogViews.Show(content, Open).SubscribeSafe(chosen.Add);

        await Assert.That(errors.Count).IsEqualTo(1);
        await Assert.That(window.SystemFileRequests.Count).IsEqualTo(1);
        await Assert.That(chosen.Count).IsEqualTo(1);
    }

    /// <summary>Verifies the item view list's answers for elements, items and changes it does not hold or that do not say where.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ItemViews_HandleUnusualChanges()
    {
        using var panel = new Column();
        var failures = new List<Exception>();
        var items = new List<string?> { "a", null, "b", "none" };
        using var list = new ItemViewList<string?>(panel, static item => item == "none" ? null : Label(item!), failures.Add);
        list.Reset(items);
        list.Select("b");
        using var unknown = new Label();
        var stranger = list.ItemOf(unknown);

        items.Add("c");
        list.Apply(new(NotifyCollectionChangedAction.Add, (object?)"c"));
        list.Apply(new(NotifyCollectionChangedAction.Remove, (object?)"c"));
        items.RemoveAt(items.Count - 1);
        list.Apply(new(NotifyCollectionChangedAction.Replace, (object?)"x", (object?)"a"));
        list.Apply(new(NotifyCollectionChangedAction.Move, (object?)"a", Past, 0));
        list.Apply(new(NotifyCollectionChangedAction.Move, (object?)"a", 0, Past));
        list.Apply(new(NotifyCollectionChangedAction.Move, (object?)"a", 1, 1));
        list.Apply(new(NotifyCollectionChangedAction.Move, new List<string> { "a", "b" }, 0, 1));

        await Assert.That(stranger).IsNull();
        await Assert.That(panel.Children.Count).IsEqualTo(items.Count);
        await Assert.That(panel.Children[1].IsVisible).IsFalse();
        await Assert.That(panel.Children[3].IsVisible).IsFalse();
        await Assert.That(failures).IsEmpty();
    }

    /// <summary>Verifies that a view that fails to build during a change is reported, and the selection is put back after it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ItemViews_FailingViewIsReported()
    {
        using var panel = new Column();
        var failures = new List<Exception>();
        var selections = new List<int>();
        var items = new TrackedList();
        using var list = new ItemViewList<string>(panel, static item => item == "bad" ? throw new InvalidOperationException(item) : Label(item), failures.Add);
        list.Reset(items);
        using var selected = new Signal<string?>();
        using var following = list.FollowSelection(selected, selections.Add, failures.Add);
        selected.OnNext("a");

        items.Add("a");
        items.Add("bad");

        await Assert.That(failures.Count).IsEqualTo(1);
        await Assert.That(selections).IsEquivalentTo([-1, 0, 0]);
    }

    /// <summary>Verifies that a property read that fails ends the observation with the failure, and later reports are ignored.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PropertyRead_FailureEndsTheObservation()
    {
        var model = new ReportingModel();
        var errors = new List<Exception>();
        var values = new List<int>();
        using var observing = PropertyChanges.Observe(model, nameof(ReportingModel.Value), static source => source.Value > 0 ? throw new InvalidOperationException("Unreadable.") : source.Value)
            .SubscribeSafe(values.Add, errors.Add);

        model.Value = 1;
        model.Report(nameof(ReportingModel.Value));
        model.Report(nameof(ReportingModel.Value));

        await Assert.That(values).IsEquivalentTo([0]);
        await Assert.That(errors.Count).IsEqualTo(1);
        await Assert.That(model.IsFollowed).IsFalse();
    }

    /// <summary>Verifies that a report reaching a subscription after it ends changes nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PropertySubscription_IgnoresLateReports()
    {
        var model = new ReportingModel();
        var values = new List<int>();
        var observer = new ObserverList(values);
        var subscription = new PropertySubscription<ReportingModel, int>(model, nameof(ReportingModel.Value), observer, static source => source.Value);
        subscription.Start();
        subscription.Dispose();

        subscription.OnChanged(model, new(nameof(ReportingModel.Value)));

        await Assert.That(values).IsEquivalentTo([0]);
    }

    /// <summary>Verifies that an element outside any dialog finds none, and a dialog action on it does nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DialogAction_OutsideDialogDoesNothing()
    {
        using var alone = new Button { DialogAction = DialogAction.Accept };
        using var column = new Column();
        using var inner = new Button { DialogAction = DialogAction.Cancel };
        column.Add(inner);

        alone.Click();
        inner.Click();

        await Assert.That(DialogActions.DialogOf(alone)).IsNull();
        await Assert.That(DialogActions.DialogOf(inner)).IsNull();
    }

    /// <summary>Verifies that the window title follows the property, ignores an unchanged title and treats none as empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WindowTitle_FollowsTheProperty()
    {
        using var window = new FakeWindow(Width, Height);
        using var content = new Column();
        using var ui = UiWindow.Attach(window, content, new("First", 0, 0));

        ui.Title = Second;
        var second = window.Title;
        ui.Title = Second;
        ui.Title = null!;

        await Assert.That(second).IsEqualTo(Second);
        await Assert.That(ui.Title).IsEqualTo(string.Empty);
        await Assert.That(window.Title).IsEqualTo(string.Empty);
    }

    /// <summary>Verifies that a shown view's title binding sets the window title as the view model changes, and ends with the window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Show_BindsTheTitle()
    {
        using var window = new FakeWindow(Width, Height);
        var model = new LibraryViewModel();
        var book = new BookViewModel(Shown);
        model.Books.Add(book);
        model.Selected = book;
        var view = new LibraryView();

        var ui = UiWindow.Show(window, view, model, new("Library", 0, 0), null);
        var first = window.Title;
        book.Title = Second;
        var second = window.Title;
        ui.Dispose();

        await Assert.That(first).IsEqualTo(Shown);
        await Assert.That(second).IsEqualTo(Second);
        await Assert.That(book.IsFollowed).IsFalse();
    }

    /// <summary>Verifies that the clipboard answers copy text to the window's clipboard and paste it back, and do nothing without one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Clipboard_CopiesAndPastes()
    {
        using var window = new FakeWindow(Width, Height);
        var root = new Column();
        using var ui = UiWindow.Attach(window, root, new("Clipboard", 0, 0));
        var answers = new List<object?>();
        var failures = new List<Exception>();
        ui.Host.Clipboard = null;
        using (ClipboardViews.Copy(root, Shown).SubscribeSafe(copied => answers.Add(copied), failures.Add))
        using (ClipboardViews.Paste(root).SubscribeSafe(answers.Add, failures.Add))
        {
            var clipboard = new MemoryClipboard();
            ui.Host.Clipboard = clipboard;
            using var none = ClipboardViews.Copy(root, null).SubscribeSafe(copied => answers.Add(copied), failures.Add);
            using var copy = ClipboardViews.Copy(root, Shown).SubscribeSafe(copied => answers.Add(copied), failures.Add);
            using var paste = ClipboardViews.Paste(root).SubscribeSafe(answers.Add, failures.Add);
            using var nowhere = ClipboardViews.Paste(new Label()).SubscribeSafe(answers.Add, failures.Add);
        }

        await Assert.That(answers).IsEquivalentTo(ClipboardAnswers);
        await Assert.That(failures).IsEmpty();
    }

    /// <summary>
    /// Verifies that a view that fails to bind closes the window it was shown in, and that a title given to a tree in no window waits
    /// for the window the tree is attached to.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Show_FailingBindDisposesTheWindow()
    {
        using var window = new FakeWindow(Width, Height);
        using var alone = new Column();
        var errors = new List<Exception>();
        using var titles = WindowTitles.Follow(alone, Signal.Return<string?>(Second), errors.Add);
        var waiting = alone.ElementState.WaitingTitle;

        using var view = new FailingView();
        var failure = Assert.Throws<InvalidOperationException>(() => UiWindow.Show(window, view, Shown, new("Failing", 0, 0), null));

        using var later = new FakeWindow(Width, Height);
        using var ui = UiWindow.Attach(later, alone, new("First", 0, 0));

        await Assert.That(failure).IsNotNull();
        await Assert.That(errors).IsEmpty();
        await Assert.That(waiting).IsEqualTo(Second);
        await Assert.That(alone.ElementState.WaitingTitle).IsNull();
        await Assert.That(ui.Title).IsEqualTo(Second);
        await Assert.That(ui.Options.Title).IsEqualTo(Second);
        await Assert.That(later.Title).IsEqualTo(Second);
    }

    /// <summary>Verifies that the window's full screen state follows each change, and a repeated value asks for nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FullScreen_FollowsTheValues()
    {
        using var window = new FakeWindow(Width, Height);
        using var content = new Column();
        using var ui = UiWindow.Attach(window, content, new("Show", 0, 0));
        using var states = new Signal<bool>();
        var errors = new List<Exception>();
        using var following = WindowFullScreen.Follow(content, states, errors.Add);

        states.OnNext(false);
        states.OnNext(true);
        states.OnNext(true);
        var during = ui.IsFullScreen;
        ui.IsFullScreen = false;

        await Assert.That(errors).IsEmpty();
        await Assert.That(during).IsTrue();
        await Assert.That(window.FullScreenAsked).IsEquivalentTo(OnThenOff);
    }

    /// <summary>
    /// Verifies that a full screen state given before the tree is in a window waits for it and is asked once the window is shown, and
    /// that a tree inside another tree asks for nothing.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FullScreen_WaitsForTheWindow()
    {
        using var window = new FakeWindow(Width, Height);
        using var outer = new Column();
        var inner = new Column();
        outer.Add(inner);
        var errors = new List<Exception>();
        using var ignored = WindowFullScreen.Follow(inner, Signal.Return(true), errors.Add);
        using var states = WindowFullScreen.Follow(outer, Signal.Return(true), errors.Add);
        var waiting = outer.ElementState.WaitingFullScreen;

        using var ui = UiWindow.Attach(window, outer, new("Show", 0, 0));

        await Assert.That(errors).IsEmpty();
        await Assert.That(inner.ElementState.WaitingFullScreen).IsNull();
        await Assert.That(waiting).IsTrue();
        await Assert.That(outer.ElementState.WaitingFullScreen).IsNull();
        await Assert.That(ui.IsFullScreen).IsTrue();
        await Assert.That(window.FullScreenAsked).IsEquivalentTo(OnOnce);
    }

    /// <summary>Verifies that pumping runs posted work without waiting for an event.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pump_RunsPostedWork()
    {
        using var window = new FakeWindow(Width, Height);
        using var content = new Column();
        using var ui = UiWindow.Attach(window, content, new("Work", 0, 0));
        var ran = 0;

        // The second callback is posted while the first drain runs, so the pump reads events without waiting and runs it after.
        ui.Context.Post(
            _ =>
            {
                ran++;
                ui.Context.Post(_ => ran++, null);
            },
            null);

        ui.Pump(int.MaxValue);

        await Assert.That(ran).IsEqualTo(1 + 1);
        await Assert.That(ui.Context.Waiting).IsEqualTo(0);
    }

    /// <summary>Verifies that a blocking call from another thread is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WindowContext_RefusesSendFromAnotherThread()
    {
        using var window = new FakeWindow(1, 1);
        var context = new WindowSynchronizationContext(window);
        var answer = new TaskCompletionSource<Exception?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var other = new Thread(() =>
        {
            try
            {
                context.Send(static _ => { }, null);
                answer.SetResult(null);
            }
            catch (NotSupportedException refused)
            {
                answer.SetResult(refused);
            }
        });
        other.Start();

        var failure = await answer.Task;

        await Assert.That(failure).IsTypeOf<NotSupportedException>();
    }

    /// <summary>Makes a bound label view.</summary>
    /// <param name="text">The label's text.</param>
    /// <returns>The view.</returns>
    private static BoundView Label(string text) => new(new Label { Text = text }, new MultipleDisposable());

    /// <summary>A list that reports additions, with the place of each.</summary>
    private sealed class TrackedList : IEnumerable<string>, INotifyCollectionChanged
    {
        /// <summary>The items.</summary>
        private readonly List<string> _items = [];

        /// <inheritdoc/>
        public event NotifyCollectionChangedEventHandler? CollectionChanged;

        /// <summary>Adds an item and reports it.</summary>
        /// <param name="item">The item.</param>
        public void Add(string item)
        {
            _items.Add(item);
            CollectionChanged?.Invoke(this, new(NotifyCollectionChangedAction.Add, item, _items.Count - 1));
        }

        /// <inheritdoc/>
        public IEnumerator<string> GetEnumerator() => _items.GetEnumerator();

        /// <inheritdoc/>
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    /// <summary>An observer that keeps the values it is given.</summary>
    /// <param name="values">Where the values go.</param>
    private sealed class ObserverList(List<int> values) : IObserver<int>
    {
        /// <inheritdoc/>
        public void OnCompleted()
        {
        }

        /// <inheritdoc/>
        public void OnError(Exception error)
        {
        }

        /// <inheritdoc/>
        public void OnNext(int value) => values.Add(value);
    }
}
