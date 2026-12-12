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

/// <summary>Checks that file and folder dialogs use the system chooser where available, and the drawn chooser otherwise.</summary>
public sealed class FileDialogsTests
{
    /// <summary>The test window's width.</summary>
    private const int Width = 640;

    /// <summary>The test window's height.</summary>
    private const int Height = 480;

    /// <summary>Sample PDF file name.</summary>
    private const string GuidePdf = "guide.pdf";

    /// <summary>PDF extension glob.</summary>
    private const string PdfGlob = "*.pdf";

    /// <summary>Sample text file name.</summary>
    private const string ReadmeTxt = "readme.txt";

    /// <summary>Sample binary file name.</summary>
    private const string AnyBin = "any.bin";

    /// <summary>Verifies that null arguments are rejected immediately.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NullArguments_Throw()
    {
        using var window = new FakeWindow(Width, Height);
        using var ui = Open(window);
        var request = new FilePickerRequest(string.Empty, null, false, false, string.Empty);

        await Assert.That(() => FileDialogs.Show((UiWindow)null!, request)).Throws<ArgumentNullException>();
        await Assert.That(() => FileDialogs.Show(ui, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => FileDialogs.Show(null!, ui.Host, request)).Throws<ArgumentNullException>();
        await Assert.That(() => FileDialogs.Show(window, null!, request)).Throws<ArgumentNullException>();
        await Assert.That(() => FileDialogs.Show(window, ui.Host, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => FileDialogs.ShowDrawn(null!, request)).Throws<ArgumentNullException>();
        await Assert.That(() => FileDialogs.ShowDrawn(ui.Host, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that a window with a native file chooser uses it without drawing a dialog.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SystemPicker_IsUsedWhenAvailable()
    {
        using var window = new FakeWindow(Width, Height) { HasSystemFilePicker = true };
        window.SystemPaths.Add("/chosen/report.pdf");
        using var ui = Open(window);
        var answers = new List<string[]>();
        var request = new FilePickerRequest(string.Empty, null, false, false, "Open PDF");

        using var shown = FileDialogs.Show(ui, request).SubscribeSafe(answers.Add);

        await Assert.That(answers.Count).IsEqualTo(1);
        await Assert.That(answers[0]).IsEquivalentTo(["/chosen/report.pdf"]);
        await Assert.That(window.SystemFileRequests.Count).IsEqualTo(1);
        await Assert.That(ui.Host.Dialog).IsNull();
    }

    /// <summary>Verifies single-file opening, folder navigation, filter switching, row activation and cleared-entry selection.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DrawnSingleOpen_NavigatesFiltersAndAnswers()
    {
        using var workspace = new TempWorkspace();
        var sub = Directory.CreateDirectory(Path.Combine(workspace.Path, "docs")).FullName;
        var pdf = Path.Combine(sub, GuidePdf);
        var txt = Path.Combine(sub, "notes.txt");
        await File.WriteAllTextAsync(pdf, "pdf");
        await File.WriteAllTextAsync(txt, "txt");

        using var window = new FakeWindow(Width, Height);
        using var ui = Open(window);
        var answers = new List<string[]>();
        var request = new FilePickerRequest(workspace.Path, null, false, false, string.Empty) { Filters = [new("PDF files", [PdfGlob])] };

        using (FileDialogs.Show(ui, request).SubscribeSafe(answers.Add))
        {
            var dialog = ui.Host.Dialog!;
            var list = dialog.Children.OfType<ListView>().Single();
            var field = dialog.Children.OfType<TextField>().Single();
            var filters = dialog.Children.OfType<ComboBox>().Single();
            var accept = Buttons(dialog).Single(static b => b.IsDefault);
            var up = NavUp(dialog);

            accept.Click();
            await Assert.That(answers).IsEmpty();

            list.Choose(0);
            accept.Click();
            await Assert.That(list.Items).IsEquivalentTo([GuidePdf]);

            filters.Choose(1);
            await Assert.That(list.Items).IsEquivalentTo([GuidePdf, "notes.txt"]);

            up.Click();
            list.Choose(0);
            list.Activate();

            list.Choose(0);
            await Assert.That(field.Text).IsEqualTo(GuidePdf);
            field.Text = string.Empty;
            accept.Click();
        }

        using (FileDialogs.ShowDrawn(ui.Host, request with { Folder = sub }).SubscribeSafe(answers.Add))
        {
            var list = ui.Host.Dialog!.Children.OfType<ListView>().Single();
            list.Choose(0);
            list.Activate();
        }

        await Assert.That(answers.Count).IsEqualTo(1 + 1);
        await Assert.That(answers[0]).IsEquivalentTo([pdf]);
        await Assert.That(answers[1]).IsEquivalentTo([pdf]);
    }

    /// <summary>Verifies multi-file opening with checkboxes, empty-selection refusal and row activation.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DrawnMultiOpen_ReturnsCheckedFilesInOrder()
    {
        using var workspace = new TempWorkspace();
        _ = Directory.CreateDirectory(Path.Combine(workspace.Path, "sub"));
        var first = Path.Combine(workspace.Path, "alpha.pdf");
        var second = Path.Combine(workspace.Path, "beta.pdf");
        await File.WriteAllTextAsync(first, "a");
        await File.WriteAllTextAsync(second, "b");

        using var window = new FakeWindow(Width, Height);
        using var ui = Open(window);
        var answers = new List<string[]>();
        var request = new FilePickerRequest(workspace.Path, null, true, false, string.Empty);

        using (FileDialogs.ShowDrawn(ui.Host, request).SubscribeSafe(answers.Add))
        {
            var dialog = ui.Host.Dialog!;
            var list = dialog.Children.OfType<ListView>().Single();
            var field = dialog.Children.OfType<TextField>().Single();
            var accept = Buttons(dialog).Single(static b => b.IsDefault);

            accept.Click();
            await Assert.That(answers).IsEmpty();

            list.Choose(1);
            await Assert.That(field.Text).IsEqualTo(string.Empty);

            list.Toggle(1);
            list.Toggle(1 + 1);
            accept.Click();
        }

        using (FileDialogs.ShowDrawn(ui.Host, request).SubscribeSafe(answers.Add))
        {
            var list = ui.Host.Dialog!.Children.OfType<ListView>().Single();
            list.Toggle(1);
            list.Choose(1 + 1);
            list.Activate();
        }

        await Assert.That(answers.Count).IsEqualTo(1 + 1);
        await Assert.That(answers[0]).IsEquivalentTo([first, second]);
        await Assert.That(answers[1]).IsEquivalentTo([first, second]);
    }

    /// <summary>Verifies saving appends the filter extension and enters typed directories, and folder mode chooses directories.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DrawnSaveAndFolder_HandleTypedPaths()
    {
        using var workspace = new TempWorkspace();
        var child = Directory.CreateDirectory(Path.Combine(workspace.Path, "exports")).FullName;
        var existing = Path.Combine(workspace.Path, ReadmeTxt);
        await File.WriteAllTextAsync(existing, "hi");

        using var window = new FakeWindow(Width, Height);
        using var ui = Open(window);
        var answers = new List<string[]>();
        var saveRequest = new FilePickerRequest(workspace.Path, "draft", false, false, string.Empty) { Filters = [new("PDF", [PdfGlob]), new("Everything", ["*.*"])] };

        using (FileDialogs.ShowDrawn(ui.Host, saveRequest).SubscribeSafe(answers.Add))
        {
            var dialog = ui.Host.Dialog!;
            var field = dialog.Children.OfType<TextField>().Single();
            var accept = Buttons(dialog).Single(static b => b.IsDefault);
            field.Text = "exports";
            accept.Click();
            await Assert.That(field.Text).IsEqualTo(string.Empty);
            field.Text = "final";
            accept.Click();
        }

        var folderRequest = new FilePickerRequest(workspace.Path, null, false, true, string.Empty) { Filters = [new("Ignored", [PdfGlob])] };
        using (FileDialogs.ShowDrawn(ui.Host, folderRequest).SubscribeSafe(answers.Add))
        {
            var dialog = ui.Host.Dialog!;
            var field = dialog.Children.OfType<TextField>().Single();
            var accept = Buttons(dialog).Single(static b => b.IsDefault);
            field.Text = ReadmeTxt;
            accept.Click();
            await Assert.That(answers.Count).IsEqualTo(1);
            field.Text = string.Empty;
            accept.Click();
        }

        await Assert.That(answers[0]).IsEquivalentTo([Path.Combine(child, "final.pdf")]);
        await Assert.That(answers[1]).IsEquivalentTo([workspace.Path]);
    }

    /// <summary>Verifies Cancel, Escape and typed open-file validation.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DrawnCancelEscapeAndTypedValidation_AnswerAsExpected()
    {
        using var workspace = new TempWorkspace();
        var existing = Path.Combine(workspace.Path, ReadmeTxt);
        await File.WriteAllTextAsync(existing, "hi");

        using var window = new FakeWindow(Width, Height);
        using var ui = Open(window);
        var answers = new List<string[]>();
        var saveRequest = new FilePickerRequest(workspace.Path, "draft", false, false, string.Empty);

        using (FileDialogs.ShowDrawn(ui.Host, saveRequest).SubscribeSafe(answers.Add))
        {
            Buttons(ui.Host.Dialog!).Single(static b => !b.IsDefault).Click();
        }

        using (FileDialogs.ShowDrawn(ui.Host, saveRequest).SubscribeSafe(answers.Add))
        {
            window.Raise(new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Escape, 0));
        }

        using (FileDialogs.ShowDrawn(ui.Host, new(workspace.Path, null, false, false, "Pick")).SubscribeSafe(answers.Add))
        {
            var dialog = ui.Host.Dialog!;
            var field = dialog.Children.OfType<TextField>().Single();
            var accept = Buttons(dialog).Single(static b => b.IsDefault);
            field.Text = "missing.txt";
            accept.Click();
            field.Text = ReadmeTxt;
            accept.Click();
        }

        await Assert.That(answers[0]).IsEmpty();
        await Assert.That(answers[1]).IsEmpty();
        await Assert.That(answers[1 + 1]).IsEquivalentTo([existing]);
    }

    /// <summary>Verifies path, filter and extension edge cases in <see cref="FileDialogPaths"/>.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FileDialogPaths_HandlesRootsMissingFoldersAndWildcardFilters()
    {
        var root = Path.GetPathRoot(Environment.CurrentDirectory)!;
        var missing = Path.Combine(Environment.CurrentDirectory, Guid.NewGuid().ToString("N"));
        var emptyPatterns = new FileFilter("Plain", []);
        var complexFilter = new FileFilter("Archives", ["Makefile", "*.", "*.a*", "*.b?", "*.tar"]);

        await Assert.That(FileDialogPaths.StartFolder(null)).IsEqualTo(Environment.CurrentDirectory);
        await Assert.That(FileDialogPaths.StartFolder("   ")).IsEqualTo(Environment.CurrentDirectory);
        await Assert.That(FileDialogPaths.StartFolder(missing)).IsEqualTo(Environment.CurrentDirectory);
        await Assert.That(FileDialogPaths.ParentOrSelf(root)).IsEqualTo(root);
        await Assert.That(FileDialogPaths.FormatFilter(emptyPatterns)).IsEqualTo("Plain");
        await Assert.That(FileDialogPaths.MatchesFilter(AnyBin, null)).IsTrue();
        await Assert.That(FileDialogPaths.MatchesFilter(AnyBin, emptyPatterns)).IsTrue();
        await Assert.That(FileDialogPaths.MatchesFilter(AnyBin, new("NoMatch", [string.Empty, "*.xyz"]))).IsFalse();
        await Assert.That(FileDialogPaths.ApplySaveExtension("doc.txt", complexFilter)).IsEqualTo("doc.txt");
        await Assert.That(FileDialogPaths.ApplySaveExtension("doc", null)).IsEqualTo("doc");
        await Assert.That(FileDialogPaths.ApplySaveExtension("doc", emptyPatterns)).IsEqualTo("doc");
        await Assert.That(FileDialogPaths.ApplySaveExtension("doc", complexFilter)).IsEqualTo("doc.tar");
        await Assert.That(FileDialogPaths.ListEntries(missing, false, null)).IsEmpty();
        await Assert.That(FileDialogPaths.ListEntries(string.Empty, false, null)).IsEmpty();
    }

    /// <summary>Gets a dialog's footer buttons.</summary>
    /// <param name="dialog">The dialog.</param>
    /// <returns>The buttons.</returns>
    private static List<Button> Buttons(Dialog dialog) =>
        [.. dialog.Children.OfType<DialogButtons>().SelectMany(static row => row.Children).OfType<Button>()];

    /// <summary>Gets the Up button from the dialog's navigation bar.</summary>
    /// <param name="dialog">The dialog.</param>
    /// <returns>The Up button.</returns>
    private static Button NavUp(Dialog dialog) =>
        dialog.Children.OfType<Row>().Single().Children.OfType<Button>().Single();

    /// <summary>Opens a test window on an empty column.</summary>
    /// <param name="window">The fake window.</param>
    /// <returns>The attached UI window.</returns>
    private static UiWindow Open(FakeWindow window)
    {
        var ui = UiWindow.Attach(window, new Column(), new("Files", 0, 0));
        window.Raise(new(WindowEventKind.Exposed, 0, 0, 0, 0));
        return ui;
    }

    /// <summary>Owns a temporary directory for one test.</summary>
    private sealed class TempWorkspace : IDisposable
    {
        /// <summary>Initializes a new instance of the <see cref="TempWorkspace"/> class.</summary>
        internal TempWorkspace() =>
            Path = Directory.CreateDirectory(System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"hp-files-{Guid.NewGuid():N}")).FullName;

        /// <summary>Gets the temporary directory path.</summary>
        internal string Path { get; }

        /// <inheritdoc/>
        public void Dispose()
        {
            if (Directory.Exists(Path))
            {
                Directory.Delete(Path, true);
            }
        }
    }
}
