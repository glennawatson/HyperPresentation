// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Layouts;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>
/// Checks the class the generator writes from LibraryView.ui.json: binding paths followed through change reports, commands, item
/// views with selection, a content view and requests answered with dialogs.
/// </summary>
public sealed class LibraryBindingTests
{
    /// <summary>The question the dialog tests ask.</summary>
    private const string Asked = "Remove it?";

    /// <summary>Verifies that a path follows the selected object and its own changes, and gives the default without one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Path_FollowsEveryStep()
    {
        var view = new LibraryView();
        using var content = view.Content;
        var model = new LibraryViewModel();
        var book = new BookViewModel("Dune");
        using var bindings = view.Bind(model);

        model.Selected = book;
        var picked = view.Heading.Text;
        book.Title = "Emma";
        var renamed = view.Heading.Text;
        model.Selected = null;

        await Assert.That(picked).IsEqualTo("Dune");
        await Assert.That(renamed).IsEqualTo("Emma");
        await Assert.That(view.Heading.Text).IsEqualTo(string.Empty);
    }

    /// <summary>Verifies that a two-way path writes the user's edits to the object the path gives now.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Path_WritesEditsToTheLatestObject()
    {
        var view = new LibraryView();
        using var content = view.Content;
        var model = new LibraryViewModel();
        var first = new BookViewModel("Dune");
        var second = new BookViewModel("Emma");
        using var bindings = view.Bind(model);

        model.Selected = first;
        model.Selected = second;
        view.Editor.Edit("Persuasion", 1);

        await Assert.That(first.Title).IsEqualTo("Dune");
        await Assert.That(second.Title).IsEqualTo("Persuasion");
    }

    /// <summary>Verifies that a command runs with its bound parameter, or the signal's value, and enables its element while it can run.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Command_RunsAndEnables()
    {
        var view = new LibraryView();
        using var content = view.Content;
        var model = new LibraryViewModel();
        var book = new BookViewModel("Dune");
        using var bindings = view.Bind(model);

        model.Selected = book;
        view.Remove.Click();
        view.Add.Click();
        model.Remove.CanRun = false;

        await Assert.That(model.Remove.Runs.Count).IsEqualTo(1);
        await Assert.That(model.Remove.Runs[0]).IsSameReferenceAs(book);
        await Assert.That(model.Add.Runs.Count).IsEqualTo(1);
        await Assert.That(model.Add.Runs[0]).IsEqualTo(RxVoid.Default);
        await Assert.That(view.Remove.IsEnabled).IsFalse();
        await Assert.That(view.Add.IsEnabled).IsTrue();
    }

    /// <summary>Verifies that item views follow the collection's changes in its order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ItemViews_FollowTheCollection()
    {
        var view = new LibraryView();
        using var content = view.Content;
        var model = new LibraryViewModel();
        using var bindings = view.Bind(model);

        model.Books.Add(new("Dune"));
        model.Books.Add(new("Emma"));
        model.Books.Insert(0, new("Ulysses"));
        model.Books.Move(0, model.Books.Count - 1);
        model.Books[1] = new("Beloved");
        model.Books.RemoveAt(0);

        await Assert.That(Headers(view.Books)).IsEquivalentTo(["Beloved", "Ulysses"]);

        model.Books.Clear();

        await Assert.That(view.Books.Children.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that the panel's selection and the view model's follow each other, and a closed tab reports its item.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ItemViews_KeepSelectionInStep()
    {
        var view = new LibraryView();
        using var content = view.Content;
        var model = new LibraryViewModel();
        var first = new BookViewModel("Dune");
        var second = new BookViewModel("Emma");
        model.Books.Add(first);
        model.Books.Add(second);
        using var bindings = view.Bind(model);

        model.Selected = second;
        var followed = view.Books.SelectedIndex;
        view.Books.Choose(0);
        view.Books.RequestClose(1);

        await Assert.That(followed).IsEqualTo(1);
        await Assert.That(model.Selected).IsSameReferenceAs(first);
        await Assert.That(model.Closed).IsEquivalentTo([second]);
    }

    /// <summary>Verifies that a menu shows one item per book, and that choosing one hands its book to the menu's itemClicked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MenuItemViews_HandOnTheChosenItem()
    {
        var view = new BookMenuView();
        using var content = view.Content;
        var model = new LibraryViewModel();
        var first = new BookViewModel("Dune");
        var second = new BookViewModel("Emma");
        model.Books.Add(first);
        model.Books.Add(second);
        using var bindings = view.Bind(model);

        string[] titles = [.. view.Books.Children.OfType<MenuItem>().Select(static item => item.Text)];
        ((MenuItem)view.Books.Children[1]).Click();
        view.Books.Click();

        await Assert.That(titles).IsEquivalentTo(["Dune", "Emma"]);
        await Assert.That(model.Closed).IsEquivalentTo([second]);
    }

    /// <summary>Verifies that an item outside a menu signals only its own click, and that a disposed menu completes its item signal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ItemClicked_CompletesWithTheMenu()
    {
        var menu = new MenuItem { Text = "Menu" };
        var item = new MenuItem { Text = "Item" };
        using var alone = new MenuItem { Text = "Alone" };
        menu.Add(item);
        var chosen = new List<IElement>();
        var completed = false;
        using var watch = menu.ItemClicked.Subscribe(chosen.Add, () => completed = true);

        alone.Click();
        item.Click();
        menu.Dispose();

        await Assert.That(chosen.Count).IsEqualTo(1);
        await Assert.That(chosen[0]).IsSameReferenceAs(item);
        await Assert.That(completed).IsTrue();
    }

    /// <summary>Verifies that the content view shows the named view of the selected object and swaps it on change.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ContentView_ShowsTheSelectedObject()
    {
        var view = new LibraryView();
        using var content = view.Content;
        var model = new LibraryViewModel();
        using var bindings = view.Bind(model);

        model.Selected = new("Dune");
        var shown = ((Label)((Column)view.Detail.Children[0]).Children[0]).Text;
        model.Selected = null;

        await Assert.That(shown).IsEqualTo("Dune");
        await Assert.That(view.Detail.Children.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that a request is answered by a dialog of its input: accepted by one button, refused by the other.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Interaction_AnswersWithADialog()
    {
        var view = new LibraryView();
        var model = new LibraryViewModel();
        using var driver = new ElementDriver(view.Content);
        using var bindings = view.Bind(model);

        var yes = model.Confirm.Ask(new(Asked));
        var shown = driver.Host.Dialog!;
        ButtonFor(shown, DialogAction.Accept).Click();
        var no = model.Confirm.Ask(new(Asked));
        ButtonFor(driver.Host.Dialog!, DialogAction.Cancel).Click();

        await Assert.That(shown.Title).IsEqualTo(Asked);
        await Assert.That(yes.Output).IsTrue();
        await Assert.That(no.IsAnswered).IsTrue();
        await Assert.That(no.Output).IsFalse();
        await Assert.That(driver.Host.Dialog).IsNull();
    }

    /// <summary>Verifies that a request for files shows the chooser, which closes when the request is dropped.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Interaction_ShowsTheFileChooser()
    {
        var view = new LibraryView();
        var model = new LibraryViewModel();
        using var driver = new ElementDriver(view.Content);
        using var bindings = view.Bind(model);

        var asked = model.PickFiles.Ask(RxVoid.Default);
        var shown = driver.Host.Dialog;
        asked.Running!.Dispose();

        await Assert.That(shown).IsNotNull();
        await Assert.That(shown!.Title).IsEqualTo("Open books");
    }

    /// <summary>Verifies that disposing the bindings stops following the view model and empties the bound panels.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_UnlinksEverything()
    {
        var view = new LibraryView();
        using var content = view.Content;
        var model = new LibraryViewModel();
        var book = new BookViewModel("Dune");
        model.Books.Add(book);
        var bindings = view.Bind(model);
        model.Selected = book;

        bindings.Dispose();

        await Assert.That(book.IsFollowed).IsFalse();
        await Assert.That(model.Remove.IsFollowed).IsFalse();
        await Assert.That(model.Confirm.Handler).IsNull();
        await Assert.That(view.Books.Children.Count).IsEqualTo(0);
        await Assert.That(view.Detail.Children.Count).IsEqualTo(0);
    }

    /// <summary>Gets the headers of a tab view's pages.</summary>
    /// <param name="tabs">The tab view.</param>
    /// <returns>The headers, in order.</returns>
    private static List<string> Headers(TabView tabs) => [.. tabs.Children.Select(static page => ((TabPage)page).Header)];

    /// <summary>Gets a dialog's button by what it does, as the platform's convention sets the order of the buttons.</summary>
    /// <param name="dialog">The dialog.</param>
    /// <param name="action">What the button does.</param>
    /// <returns>The button.</returns>
    private static Button ButtonFor(Dialog dialog, DialogAction action) =>
        ((DialogButtons)dialog.Children[0]).Children.OfType<Button>().Single(button => button.DialogAction == action);
}
