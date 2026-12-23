// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using ReactiveUI.Primitives;

namespace HyperPresentation.Automation.Tests;

/// <summary>Checks that a locator finds elements as a reader names them, waits until each can be used and uses it as a person would.</summary>
public sealed class UiLocatorTests
{
    /// <summary>The words typed into the field.</summary>
    private const string Typed = "Ada";

    /// <summary>The name of the button that cannot be used.</summary>
    private const string Delete = "Delete";

    /// <summary>The identifier of the drop-down list.</summary>
    private const string Colour = "colour";

    /// <summary>An identifier no element has.</summary>
    private const string Missing = "missing";

    /// <summary>The words a label is changed to.</summary>
    private const string Ready = "Ready";

    /// <summary>The reason a step gives for an element that cannot be used.</summary>
    private const string IsDisabled = "it is disabled";

    /// <summary>The reason a step gives when no element matches.</summary>
    private const string NothingMatches = "nothing matches";

    /// <summary>Verifies that a click on a button found by role and name reaches the button once.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClickAsync_OnAButton_ClicksItOnce(CancellationToken cancellationToken)
    {
        var (page, form) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;

        await page.GetByRole(AccessibleRole.Button, "Save").ClickAsync(cancellationToken);

        await Assert.That(form.Saves).IsEqualTo(1);
    }

    /// <summary>Verifies that a click with the right button does not press a button.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClickAsync_WithTheRightButton_DoesNotPress(CancellationToken cancellationToken)
    {
        var (page, form) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;

        await page.GetById("save").ClickAsync(PointerButtons.Right, KeyModifiers.None, cancellationToken);

        await Assert.That(form.Saves).IsEqualTo(0);
    }

    /// <summary>Verifies that a click waits for a disabled button to be enabled.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClickAsync_OnADisabledButton_WaitsUntilItIsEnabled(CancellationToken cancellationToken)
    {
        var (page, form) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;
        var clicks = 0;
        await page.InvokeAsync(ui => form.Delete.Clicked.SubscribeSafe(_ => clicks++), cancellationToken);

        var click = page.GetByRole(AccessibleRole.Button, Delete).ClickAsync(cancellationToken);
        await page.InvokeAsync(_ => form.Delete.IsEnabled = true, cancellationToken);
        await click;

        await Assert.That(clicks).IsEqualTo(1);
    }

    /// <summary>Verifies that a click on a button that stays disabled fails with the reason.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClickAsync_OnAButtonThatStaysDisabled_TimesOutWithTheReason(CancellationToken cancellationToken)
    {
        var (page, _) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;

        var failure = await Assert.That(() => page.GetByRole(AccessibleRole.Button, Delete).WithTimeout(SampleForm.Short).ClickAsync(cancellationToken)).Throws<TimeoutException>();

        await Assert.That(failure!.Message).Contains("click Button \"Delete\"").And.Contains(IsDisabled);
    }

    /// <summary>Verifies that a click waits for an element that is added later.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClickAsync_OnAButtonAddedLater_WaitsForIt(CancellationToken cancellationToken)
    {
        var (page, form) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;
        var clicks = 0;

        var click = page.GetByText("Later", true).ClickAsync(cancellationToken);
        await page.InvokeAsync(
            ui =>
            {
                var later = new Button { Text = "Later" };
                _ = later.Clicked.SubscribeSafe(_ => clicks++);
                form.Root.Add(later);
            },
            cancellationToken);
        await click;

        await Assert.That(clicks).IsEqualTo(1);
    }

    /// <summary>Verifies that a step on a locator that names nothing fails with the reason.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClickAsync_WhenNothingMatches_TimesOutWithTheReason(CancellationToken cancellationToken)
    {
        var (page, _) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;

        var failure = await Assert.That(() => page.GetById(Missing).WithTimeout(SampleForm.Short).ClickAsync(cancellationToken)).Throws<TimeoutException>();

        await Assert.That(failure!.Message).Contains(NothingMatches);
    }

    /// <summary>Verifies that a step that uses one element fails at once when two match, and names them.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClickAsync_WhenTwoMatch_FailsAtOnce(CancellationToken cancellationToken)
    {
        var (page, _) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;

        var two = await Assert.That(() => page.GetByRole(AccessibleRole.Button, "Copy").ClickAsync(cancellationToken)).Throws<InvalidOperationException>();
        var many = await Assert.That(() => page.GetByRole(AccessibleRole.Button).ClickAsync(cancellationToken)).Throws<InvalidOperationException>();

        await Assert.That(two!.Message).Contains("matches 2 elements (Button \"Copy\", Button \"Copy\")");
        await Assert.That(many!.Message).Contains(", ...)");
    }

    /// <summary>Verifies that the first, the last and a numbered match each name one of several.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FirstLastAndNth_EachNameOneMatch(CancellationToken cancellationToken)
    {
        var (page, _) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;
        var copies = page.GetByRole(AccessibleRole.Button, "Copy");

        var first = await copies.First.NodeAsync(cancellationToken);
        var second = await copies.Nth(1).NodeAsync(cancellationToken);
        var last = await copies.Last.NodeAsync(cancellationToken);

        await Assert.That(first.Id).IsNotEqualTo(second.Id);
        await Assert.That(last.Id).IsEqualTo(second.Id);
        await Assert.That(await copies.CountAsync(cancellationToken)).IsEqualTo(1 + 1);
        await Assert.That(await copies.Nth(1 + 1).CountAsync(cancellationToken)).IsEqualTo(0);
        await Assert.That(copies.IsEveryMatch).IsTrue();
        await Assert.That(copies.Last.IsLastMatch).IsTrue();
        await Assert.That(copies.First.IsEveryMatch || copies.First.IsLastMatch).IsFalse();
        await Assert.That(() => copies.Nth(-1)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies that a locator says what it looks for, through each level of a chain.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Describe_NamesEachLevel(CancellationToken cancellationToken)
    {
        var (page, _) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;
        var chained = page.GetByRole(AccessibleRole.ScrollPane).Last.GetByRole(AccessibleRole.Button, "Far").First;

        await Assert.That(chained.Describe()).IsEqualTo("ScrollPane [last] > Button \"Far\" [0]");
        await Assert.That(chained.Scope!.Query.Role).IsEqualTo(AccessibleRole.ScrollPane);
        await Assert.That(chained.Page).IsSameReferenceAs(page);
        await Assert.That(chained.Index).IsEqualTo(0);
        await Assert.That(chained.Timeout).IsEqualTo(page.Options.Timeout);
        await Assert.That(chained.WithTimeout(SampleForm.Short).Last.GetByText("Far").Timeout).IsEqualTo(SampleForm.Short);
        await Assert.That(() => chained.WithTimeout(TimeSpan.FromSeconds(-1))).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies that a locator below another finds only what lies below it.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Locate_BelowALocator_FindsOnlyWhatLiesBelow(CancellationToken cancellationToken)
    {
        var (page, _) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;
        var list = page.GetById("list");

        await Assert.That(await list.GetByRole(AccessibleRole.Button).CountAsync(cancellationToken)).IsEqualTo(1);
        await Assert.That(await list.GetByRole(AccessibleRole.Button, "Save").CountAsync(cancellationToken)).IsEqualTo(0);
        await Assert.That(await list.GetByText("Row 1", true).CountAsync(cancellationToken)).IsEqualTo(1);
    }

    /// <summary>Verifies that a click scrolls a button below the fold of a list into view first.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClickAsync_BelowTheFoldOfAList_ScrollsItIntoView(CancellationToken cancellationToken)
    {
        var (page, form) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;

        await page.GetByRole(AccessibleRole.Button, "Far").ClickAsync(cancellationToken);

        await Assert.That(form.FarClicks).IsEqualTo(1);
        await Assert.That(await page.InvokeAsync(_ => form.List.Scroll, cancellationToken)).IsGreaterThan(0);
    }

    /// <summary>Verifies that a click fails with the reason when a dialog lies over the element.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClickAsync_UnderADialog_TimesOutWithWhatIsInTheWay(CancellationToken cancellationToken)
    {
        var (page, form) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;
        await page.InvokeAsync(
            static ui =>
            {
                var dialog = new Dialog { Title = "Rename" };
                dialog.Add(new Button { Text = "OK" });
                ui.Host.ShowDialog(dialog);
            },
            cancellationToken);

        var failure = await Assert.That(() => page.GetById("save").WithTimeout(SampleForm.Short).ClickAsync(cancellationToken)).Throws<TimeoutException>();

        await Assert.That(failure!.Message).Contains("a dialog, popup or menu is open over it");
        await Assert.That(form.Saves).IsEqualTo(0);
        await Assert.That(await page.GetByRole(AccessibleRole.Dialog).GetByRole(AccessibleRole.Button, "OK").CountAsync(cancellationToken)).IsEqualTo(1);
    }

    /// <summary>Verifies that a click fails with the reason when the element lies outside the window, and goes ahead once the window is larger.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClickAsync_OutsideTheWindow_WaitsForTheWindowToGrow(CancellationToken cancellationToken)
    {
        const int small = 60;
        const int large = 900;
        var (page, form) = await SampleForm.OpenAsync(new() { Height = small }, cancellationToken);
        await using var closing = page;
        var save = page.GetById("save");

        var failure = await Assert.That(() => save.WithTimeout(SampleForm.Short).ClickAsync(cancellationToken)).Throws<TimeoutException>();
        await page.ResizeAsync(large, large, cancellationToken);
        await save.ClickAsync(cancellationToken);

        await Assert.That(failure!.Message).Contains("it is outside the window");
        await Assert.That(form.Saves).IsEqualTo(1);
    }

    /// <summary>Verifies that hovering puts the pointer over the element.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HoverAsync_PutsThePointerOverTheElement(CancellationToken cancellationToken)
    {
        var (page, form) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;

        await page.GetById("save").HoverAsync(cancellationToken);

        await Assert.That(await page.InvokeAsync(ui => ReferenceEquals(ui.Host.Hovered, form.Save), cancellationToken)).IsTrue();
        await Assert.That(() => page.GetById(Missing).HoverAsync(new(true))).Throws<OperationCanceledException>();
    }

    /// <summary>Verifies that turning the wheel over a list scrolls it.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScrollAsync_OverAList_ScrollsIt(CancellationToken cancellationToken)
    {
        var (page, form) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;

        await page.GetById("list").ScrollAsync(0, -1, cancellationToken);

        await Assert.That(await page.InvokeAsync(_ => form.List.Scroll, cancellationToken)).IsGreaterThan(0);
        await Assert.That(() => page.GetById(Missing).WithTimeout(SampleForm.Short).ScrollAsync(0, -1, cancellationToken)).Throws<TimeoutException>();
    }

    /// <summary>Verifies that filling a field found by its label replaces what it holds, and that an empty text clears it.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FillAsync_ReplacesWhatTheFieldHolds(CancellationToken cancellationToken)
    {
        var (page, form) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;
        var name = page.GetByLabel("Name");

        await name.FillAsync("Grace", cancellationToken);
        await name.FillAsync(Typed, cancellationToken);
        var filled = await name.TextAsync(cancellationToken);
        await name.FillAsync(string.Empty, cancellationToken);
        var cleared = await page.InvokeAsync(_ => form.Name.Text, cancellationToken);
        await name.FillAsync(string.Empty, cancellationToken);

        await Assert.That(filled).IsEqualTo(Typed);
        await Assert.That(cleared).IsEmpty();
        await Assert.That(await page.InvokeAsync(_ => form.Name.Text, cancellationToken)).IsEmpty();
        await Assert.That(() => name.FillAsync(null!, cancellationToken)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that filling waits while a field is read-only or disabled, and refuses an element that is not a text field.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FillAsync_OnWhatCannotBeFilled_SaysWhy(CancellationToken cancellationToken)
    {
        var (page, form) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;
        var name = page.GetById("name");

        await page.InvokeAsync(_ => form.Name.IsReadOnly = true, cancellationToken);
        var readOnly = await Assert.That(() => name.WithTimeout(SampleForm.Short).FillAsync(Typed, cancellationToken)).Throws<TimeoutException>();
        await page.InvokeAsync(_ => form.Name.IsEnabled = false, cancellationToken);
        var disabled = await Assert.That(() => name.WithTimeout(SampleForm.Short).FillAsync(Typed, cancellationToken)).Throws<TimeoutException>();
        var notAField = await Assert.That(() => page.GetById("save").FillAsync(Typed, cancellationToken)).Throws<InvalidOperationException>();

        await Assert.That(readOnly!.Message).Contains("it is read-only");
        await Assert.That(disabled!.Message).Contains(IsDisabled);
        await Assert.That(notAField!.Message).Contains("takes no text");
    }

    /// <summary>Verifies that a number box is filled by typing over its text, and takes the number typed.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FillAsync_OnANumberBox_TypesOverItsNumber(CancellationToken cancellationToken)
    {
        const double most = 100;
        const double typed = 42;
        var number = new NumberBox { Maximum = most, AccessibleName = "Count" };
        await using var page = await UiPage.LaunchAsync(
            () =>
            {
                var column = new Column();
                column.Add(number);
                return column;
            },
            cancellationToken);
        var count = page.GetByRole(AccessibleRole.SpinButton, "Count");

        await count.FillAsync("42", cancellationToken);
        var filled = await page.InvokeAsync(_ => number.Value, cancellationToken);
        await count.FillAsync(string.Empty, cancellationToken);

        await Assert.That(filled).IsEqualTo(typed);
        await Assert.That(await page.InvokeAsync(_ => number.Editor.Text, cancellationToken)).IsEmpty();
    }

    /// <summary>Verifies that an editor the app draws itself is filled by asking it to select everything and typing, and that one that refuses the keyboard says so.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FillAsync_OnAnEditorTheAppDraws_SelectsAllAndTypes(CancellationToken cancellationToken)
    {
        const int side = 100;
        var editor = new DrawnEditor();
        var drawn = new ListedTree { RootId = 1, TakesFocus = true };
        drawn.Nodes[1] = ListedTree.Node(1, -1, AccessibleRole.Edit, "Notes") with { Text = new("old", 0, 0, 0) };
        await using var page = await UiPage.LaunchAsync(
            () =>
            {
                var column = new Column();
                column.Add(new Canvas { IsFocusable = true, Content = editor, AccessibleContent = drawn, Width = side, Height = side });
                return column;
            },
            cancellationToken);
        var notes = page.GetByRole(AccessibleRole.Edit, "Notes");

        await notes.FillAsync(Typed, cancellationToken);
        var filled = editor.Text.ToString();
        await notes.FillAsync(string.Empty, cancellationToken);
        var cleared = editor.Text.ToString();
        await page.InvokeAsync(
            ui =>
            {
                drawn.TakesFocus = false;
                ui.Host.Focus(null);
            },
            cancellationToken);
        var refused = await Assert.That(() => notes.WithTimeout(SampleForm.Short).FillAsync(Typed, cancellationToken)).Throws<TimeoutException>();

        await Assert.That(filled).IsEqualTo(Typed);
        await Assert.That(cleared).IsEmpty();
        await Assert.That(refused!.Message).Contains("it does not take the keyboard");
    }

    /// <summary>Verifies that a double click clicks twice, and that a count of clicks must be positive.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DoubleClickAsync_ClicksTwice(CancellationToken cancellationToken)
    {
        const int many = 3;
        var (page, form) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;
        var save = page.GetById("save");

        await save.DoubleClickAsync(cancellationToken);
        var afterDouble = form.Saves;
        await save.ClickAsync(new(PointerButtons.Left, KeyModifiers.None, many), cancellationToken);

        await Assert.That(afterDouble).IsEqualTo(1 + 1);
        await Assert.That(form.Saves).IsEqualTo(1 + 1 + many);
        await Assert.That(() => save.ClickAsync(default(UiClicks), cancellationToken)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies that typing gives the element the keyboard and adds to what it holds.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TypeAsync_AddsAtTheCursor(CancellationToken cancellationToken)
    {
        var (page, _) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;
        var name = page.GetById("name");

        await name.TypeAsync("A", cancellationToken);
        await name.TypeAsync("da", cancellationToken);

        await name.WaitForTextAsync(Typed, cancellationToken);
        await Assert.That(() => name.TypeAsync(null!, cancellationToken)).Throws<ArgumentNullException>();
        await Assert.That(() => page.GetById(Missing).WithTimeout(SampleForm.Short).TypeAsync(Typed, cancellationToken)).Throws<TimeoutException>();
    }

    /// <summary>Verifies that a key pressed on an element goes to that element.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PressAsync_OnAnElement_GivesItTheKey(CancellationToken cancellationToken)
    {
        var (page, form) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;

        await page.GetByRole(AccessibleRole.CheckBox).PressAsync(Key.Space, cancellationToken);
        await page.GetByRole(AccessibleRole.CheckBox).WaitForStatesAsync(AccessibleStates.Checked | AccessibleStates.Focused, cancellationToken);
        await page.GetById("save").PressAsync(Key.Enter, KeyModifiers.None, cancellationToken);

        await Assert.That(form.Saves).IsEqualTo(1);
        await Assert.That(() => page.GetById(Missing).WithTimeout(SampleForm.Short).PressAsync(Key.Enter, cancellationToken)).Throws<TimeoutException>();
    }

    /// <summary>Verifies that focusing moves the keyboard, and says why an element cannot take it.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FocusAsync_MovesTheKeyboardOrSaysWhyNot(CancellationToken cancellationToken)
    {
        var (page, form) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;

        await page.GetById("name").FocusAsync(cancellationToken);
        var focused = await page.InvokeAsync(ui => ReferenceEquals(ui.Host.Focused, form.Name), cancellationToken);
        var failure = await Assert.That(() => page.GetByText("Reader").WithTimeout(SampleForm.Short).FocusAsync(cancellationToken)).Throws<TimeoutException>();

        await Assert.That(focused).IsTrue();
        await Assert.That(failure!.Message).Contains("it does not take the keyboard");
    }

    /// <summary>Verifies that checking clicks a box only when its mark differs, and that unchecking clears it.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CheckAsync_ClicksOnlyWhenTheMarkDiffers(CancellationToken cancellationToken)
    {
        var (page, form) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;
        var wrap = page.GetByRole(AccessibleRole.CheckBox, "Wrap lines", true);
        var changes = 0;
        await page.InvokeAsync(ui => form.Wrap.IsCheckedChanged.SubscribeSafe(_ => changes++), cancellationToken);

        await wrap.CheckAsync(cancellationToken);
        await wrap.CheckAsync(cancellationToken);
        var marked = await page.InvokeAsync(_ => form.Wrap.IsChecked, cancellationToken);
        await wrap.UncheckAsync(cancellationToken);

        await Assert.That(marked).IsTrue();
        await Assert.That(await page.InvokeAsync(_ => form.Wrap.IsChecked, cancellationToken)).IsFalse();
        await Assert.That(changes).IsEqualTo(1 + 1);
    }

    /// <summary>Verifies that checking fails with the reason when a click does not mark the element, or nothing matches.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CheckAsync_OnWhatCannotBeMarked_TimesOutWithTheReason(CancellationToken cancellationToken)
    {
        var (page, form) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;

        var unmarked = await Assert.That(() => page.GetById("save").WithTimeout(SampleForm.Short).CheckAsync(cancellationToken)).Throws<TimeoutException>();
        var disabled = await Assert.That(() => page.GetByRole(AccessibleRole.Button, Delete).WithTimeout(SampleForm.Short).CheckAsync(cancellationToken)).Throws<TimeoutException>();
        var missing = await Assert.That(() => page.GetById(Missing).WithTimeout(SampleForm.Short).CheckAsync(cancellationToken)).Throws<TimeoutException>();

        await Assert.That(unmarked!.Message).Contains("check id \"save\"").And.Contains("its mark did not change when it was clicked");
        await Assert.That(form.Saves).IsEqualTo(1);
        await Assert.That(disabled!.Message).Contains(IsDisabled);
        await Assert.That(missing!.Message).Contains(NothingMatches);
    }

    /// <summary>Verifies that a slider takes a value, and that elements without a range or that cannot be set say so.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetValueAsync_SetsARangeOrSaysWhyNot(CancellationToken cancellationToken)
    {
        const double level = 7;
        var (page, form) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;

        await page.GetByRole(AccessibleRole.Slider, "Level").SetValueAsync(level, cancellationToken);
        var noRange = await Assert.That(() => page.GetById("save").SetValueAsync(level, cancellationToken)).Throws<InvalidOperationException>();
        var refused = await Assert.That(() => page.GetByRole(AccessibleRole.ProgressBar).WithTimeout(SampleForm.Short).SetValueAsync(level, cancellationToken)).Throws<TimeoutException>();
        var missing = await Assert.That(() => page.GetById(Missing).WithTimeout(SampleForm.Short).SetValueAsync(level, cancellationToken)).Throws<TimeoutException>();

        await Assert.That(await page.InvokeAsync(_ => form.Level.Value, cancellationToken)).IsEqualTo(level);
        await Assert.That(noRange!.Message).Contains("has no range of numbers");
        await Assert.That(refused!.Message).Contains("it did not take the value");
        await Assert.That(missing!.Message).Contains(NothingMatches);
    }

    /// <summary>Verifies that an item of a drop-down list is chosen by its words, and that what cannot be chosen says why.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SelectAsync_ChoosesAnItemOrSaysWhyNot(CancellationToken cancellationToken)
    {
        var (page, form) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;
        var colour = page.GetById(Colour);

        await colour.SelectAsync("Blue", cancellationToken);
        var noItem = await Assert.That(() => colour.WithTimeout(SampleForm.Short).SelectAsync("Pink", cancellationToken)).Throws<TimeoutException>();
        var notAList = await Assert.That(() => page.GetById("save").SelectAsync("Blue", cancellationToken)).Throws<InvalidOperationException>();
        var missing = await Assert.That(() => page.GetById(Missing).WithTimeout(SampleForm.Short).SelectAsync("Blue", cancellationToken)).Throws<TimeoutException>();

        await Assert.That(await page.InvokeAsync(_ => form.Colour.SelectedText, cancellationToken)).IsEqualTo("Blue");
        await Assert.That(await colour.TextAsync(cancellationToken)).IsEqualTo("Blue");
        await Assert.That(noItem!.Message).Contains("it has no item \"Pink\"");
        await Assert.That(notAList!.Message).Contains("is not a drop-down list");
        await Assert.That(missing!.Message).Contains(NothingMatches);
        await Assert.That(() => colour.SelectAsync(null!, cancellationToken)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that an item out of sight in a long list is scrolled to with the wheel and clicked, below and above the rows shown, and that a chosen item is left alone.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SelectAsync_InALongList_ScrollsToTheItemAndClicksIt(CancellationToken cancellationToken)
    {
        const int many = 40;
        const int far = 35;
        const int near = 2;
        var combo = new ComboBox { Items = [.. Enumerable.Range(0, many).Select(static i => $"Item {i}")], Name = "long" };
        var chosen = new List<int>();
        int[] expected = [far, near, near + 1];
        _ = combo.SelectedIndexChanged.SubscribeSafe(chosen.Add);
        await using var page = await UiPage.LaunchAsync(
            () =>
            {
                var column = new Column();
                column.Add(combo);
                return column;
            },
            cancellationToken);
        var list = page.GetById("long");

        await list.SelectAsync("Item 35", cancellationToken);
        await list.SelectAsync("Item 2", cancellationToken);
        await list.SelectAsync("Item 2", cancellationToken);
        await list.ClickAsync(cancellationToken);
        await list.SelectAsync("Item 3", cancellationToken);

        await Assert.That(chosen).IsEquivalentTo(expected);
        await Assert.That(await page.InvokeAsync(static ui => ui.Host.OpenList, cancellationToken)).IsNull();
    }

    /// <summary>Verifies that an item is found by its whole words in the same capitals.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IndexOf_FindsTheWholeWords()
    {
        string[] items = ["Red", "Green"];

        await Assert.That(UiActions.IndexOf(items, "Green")).IsEqualTo(1);
        await Assert.That(UiActions.IndexOf(items, "green")).IsEqualTo(-1);
        await Assert.That(UiActions.IndexOf(items, "Gre")).IsEqualTo(-1);
        await Assert.That(UiActions.IndexOf([], "Red")).IsEqualTo(-1);
    }

    /// <summary>Verifies that an open drop-down list keeps the pointer from everything but its own box.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClickAsync_WhileADropDownListIsOpen_ReachesOnlyItsBox(CancellationToken cancellationToken)
    {
        var (page, form) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;
        var colour = page.GetById(Colour);

        await colour.ClickAsync(cancellationToken);
        var opened = await page.InvokeAsync(ui => ReferenceEquals(ui.Host.OpenList, form.Colour), cancellationToken);
        var failure = await Assert.That(() => page.GetById("save").WithTimeout(SampleForm.Short).ClickAsync(cancellationToken)).Throws<TimeoutException>();
        await colour.ClickAsync(cancellationToken);
        await page.GetById("save").ClickAsync(cancellationToken);

        await Assert.That(opened).IsTrue();
        await Assert.That(failure!.Message).Contains("a drop-down list is open over the window");
        await Assert.That(form.Saves).IsEqualTo(1);
    }

    /// <summary>Verifies that an open menu takes clicks on its items and keeps the pointer from what lies under it.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClickAsync_WhileAMenuIsOpen_ReachesOnlyItsItems(CancellationToken cancellationToken)
    {
        const int place = 40;
        const string renameWords = "Rename it";
        var (page, form) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;
        var renames = 0;
        await page.InvokeAsync(
            ui =>
            {
                var menu = new Menu();
                var rename = new MenuItem { Text = renameWords };
                _ = rename.Clicked.SubscribeSafe(_ => renames++);
                Panels.Add(menu, rename);
                Panels.Add(menu, new MenuItem { Text = "Remove" });
                ui.Host.ShowMenu(menu, place, place);
            },
            cancellationToken);

        var failure = await Assert.That(() => page.GetById("save").WithTimeout(SampleForm.Short).ClickAsync(cancellationToken)).Throws<TimeoutException>();
        await page.GetByRole(AccessibleRole.MenuItem, renameWords).ClickAsync(cancellationToken);
        await page.GetByRole(AccessibleRole.Menu).WaitForGoneAsync(cancellationToken);

        await Assert.That(failure!.Message).Contains("a dialog, popup or menu is open over it");
        await Assert.That(renames).IsEqualTo(1);
        await Assert.That(form.Saves).IsEqualTo(0);
    }

    /// <summary>Verifies that the pointer can go to an element that is no control, such as the window itself.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HoverAsync_OverTheWindow_GoesToItsMiddle(CancellationToken cancellationToken)
    {
        const int side = 100;
        await using var page = await UiPage.LaunchAsync(static () => new Column(), new() { Width = side, Height = side }, cancellationToken);

        await page.GetByRole(AccessibleRole.Window).HoverAsync(cancellationToken);

        await Assert.That(await page.InvokeAsync(_ => page.Pointer, cancellationToken)).IsEqualTo(new(side / (1 + 1), side / (1 + 1)));
    }

    /// <summary>Verifies that reading gives every match, the one element and its words.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Reads_GiveTheElementsAsAReaderIsTold(CancellationToken cancellationToken)
    {
        var (page, _) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;

        var copies = await page.GetByText("copy").AllAsync(cancellationToken);
        var save = await page.GetById("save").NodeAsync(cancellationToken);
        var label = await page.GetByText("Name", true).TextAsync(cancellationToken);

        await Assert.That(copies.Length).IsEqualTo(1 + 1);
        await Assert.That(save.Role).IsEqualTo(AccessibleRole.Button);
        await Assert.That(save.Name).IsEqualTo("Save");
        await Assert.That(label).IsEqualTo("Name");
    }

    /// <summary>Verifies that waits end when what they wait for comes about.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Waits_EndWhenTheWindowChanges(CancellationToken cancellationToken)
    {
        var (page, form) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;
        var title = page.GetByText("Reader");

        var renamed = page.GetByRole(AccessibleRole.Label, Ready, true).WaitForTextAsync(Ready, cancellationToken);
        var gone = title.WaitForGoneAsync(cancellationToken);
        var enabled = page.GetByRole(AccessibleRole.Button, Delete).WaitForAsync(static node => (node.States & AccessibleStates.Enabled) != 0, "be enabled", cancellationToken);
        await page.InvokeAsync(
            _ =>
            {
                ((Label)form.Root.Children[0]).Text = Ready;
                form.Delete.IsEnabled = true;
            },
            cancellationToken);

        await Assert.That((await renamed).Name).IsEqualTo(Ready);
        await gone;
        await Assert.That((await enabled).Name).IsEqualTo(Delete);
        await page.GetByRole(AccessibleRole.Button, "Copy").WaitForCountAsync(1 + 1, cancellationToken);
    }

    /// <summary>Verifies that waits that never come about fail with what the element was instead.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Waits_ThatNeverComeAbout_TimeOutWithWhatIsThere(CancellationToken cancellationToken)
    {
        var (page, _) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;
        var save = page.GetById("save");

        var text = await Assert.That(() => save.WithTimeout(SampleForm.Short).WaitForTextAsync("Open", cancellationToken)).Throws<TimeoutException>();
        var states = await Assert.That(() => save.WithTimeout(SampleForm.Short).WaitForStatesAsync(AccessibleStates.Checked, cancellationToken)).Throws<TimeoutException>();
        var count = await Assert.That(() => save.WithTimeout(SampleForm.Short).WaitForGoneAsync(cancellationToken)).Throws<TimeoutException>();

        await Assert.That(text!.Message).Contains("see id \"save\" show \"Open\": it is Button \"Save\" #save");
        await Assert.That(states!.Message).Contains("be Checked");
        await Assert.That(count!.Message).Contains("see 0 of id \"save\": 1 match");
        await Assert.That(() => save.WaitForAsync(null!, "be", cancellationToken)).Throws<ArgumentNullException>();
        await Assert.That(() => save.WaitForAsync(static _ => true, null!, cancellationToken)).Throws<ArgumentNullException>();
        await Assert.That(() => save.WaitForTextAsync(null!, cancellationToken)).Throws<ArgumentNullException>();
        await Assert.That(() => save.WaitForCountAsync(-1, cancellationToken)).Throws<ArgumentOutOfRangeException>();
    }
}
