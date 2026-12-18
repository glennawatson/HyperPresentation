// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Binding;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Uses the drawn file chooser over a folder of generated files, and shows and answers dialogs made from views.</summary>
public sealed class DialogFlowFuzzTests
{
    /// <summary>The most steps.</summary>
    private const int MostSteps = 20;

    /// <summary>The kinds of step.</summary>
    private const int Kinds = 12;

    /// <summary>The largest number a step carries.</summary>
    private const int Choices = 100;

    /// <summary>The side of the window.</summary>
    private const int Side = 500;

    /// <summary>The files a chooser of several offers.</summary>
    private const int Files = 3;

    /// <summary>The names of the files and folders there are, or are not.</summary>
    private static readonly string[] Names = ["a.txt", "b.md", "c", "d.TXT", "missing.txt", "inner", "..", ".", string.Empty, "inner/e.txt"];

    /// <summary>Gets one step.</summary>
    private static Gen<Step> Steps { get; } = Gen.Select(Gen.Int[0, Kinds - 1], Gen.Int[0, Choices], Gen.Int[0, Choices], static (kind, first, second) => new Step(kind, first, second));

    /// <summary>Verifies any use of the file chooser answers at most once, with paths that are under no other name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyUseOfTheFileChooser_AnswersAtMostOnce()
    {
        var folder = Directory.CreateTempSubdirectory("chooser-fuzz");
        try
        {
            _ = folder.CreateSubdirectory("inner");
            foreach (var name in (string[])["a.txt", "b.md", "c", "d.TXT", "inner/e.txt"])
            {
                await File.WriteAllTextAsync(Path.Combine(folder.FullName, name), name);
            }

            var checkedCases = 0;
            Gen.Select(Steps.Array[1, MostSteps], Gen.Int[0, Choices]).Sample(
                (steps, setup) =>
                {
                    _ = Interlocked.Increment(ref checkedCases);
                    return Choose(folder.FullName, steps, setup);
                },
                iter: FuzzCounts.CostlyIterations);

            await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
        }
        finally
        {
            folder.Delete(true);
        }
    }

    /// <summary>Verifies accepting several files answers with the checked files, and waits while none is checked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCheckedFiles_AreTheAnswer()
    {
        var folder = Directory.CreateTempSubdirectory("chooser-multi");
        try
        {
            foreach (var name in (string[])["a.txt", "b.txt", "c.txt"])
            {
                await File.WriteAllTextAsync(Path.Combine(folder.FullName, name), name);
            }

            var checkedCases = 0;
            Gen.Select(Gen.Int[0, (1 << Files) - 1], Gen.Int[0, Files - 1], Gen.Bool).Sample(
                (chosen, row, opened) =>
                {
                    _ = Interlocked.Increment(ref checkedCases);
                    return ChooseSeveral(folder.FullName, chosen, row, opened);
                },
                iter: FuzzCounts.CostlyIterations);

            await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
        }
        finally
        {
            folder.Delete(true);
        }
    }

    /// <summary>Verifies any dialog made from a view answers once when shown, and fails when it cannot be shown.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDialogFromAView_AnswersOnce()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, 1 + 1 + 1], Gen.Bool, Gen.Int[0, 1 + 1 + 1], Gen.Bool).Sample(
            (content, shown, answer, again) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return Answer(content, shown, answer, again);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Shows a dialog from a view and answers it.</summary>
    /// <param name="content">What the view holds.</param>
    /// <param name="shown">Whether the anchor is in a window.</param>
    /// <param name="answer">How the dialog is answered.</param>
    /// <param name="again">Whether a second dialog is asked for.</param>
    /// <returns><see langword="true"/> when it answered as it should.</returns>
    private static bool Answer(int content, bool shown, int answer, bool again)
    {
        using var window = new FakeWindow(Side, Side);
        using var column = new Column();
        var anchor = new Button { Text = "Ask" };
        column.Add(anchor);
        using var loose = new Button();
        using var ui = UiWindow.Attach(window, column, new("Dialogs", Side, Side));
        ui.Draw();
        var ok = new Button { Text = "OK", DialogAction = DialogAction.Accept };
        var answers = 0;
        var failures = 0;
        var dialogs = new MultipleDisposable { DialogViews.Show(shown ? anchor : loose, () => View(content, ok)).SubscribeSafe(_ => answers++, _ => failures++) };
        using var second = again ? DialogViews.Show(anchor, () => View(content, new())).SubscribeSafe(static _ => { }, static _ => { }) : null;
        ui.Draw();
        DialogActions.Apply(loose, DialogAction.Accept);
        DialogActions.Apply(anchor, DialogAction.Cancel);
        switch (answer)
        {
            case 0:
            {
                ok.Click();
                break;
            }

            case 1:
            {
                DialogActions.Apply(ok, DialogAction.Cancel);
                break;
            }

            case 1 + 1:
            {
                ui.Host.CloseDialog();
                ui.Host.CloseDialog();
                break;
            }

            default:
            {
                dialogs.Dispose();
                break;
            }
        }

        Refusals.Allow(() => dialogs.Dispose());
        return !shown || content == 0 ? failures == 1 && answers == 0 : failures == 0 && answers <= 1;
    }

    /// <summary>Makes a view.</summary>
    /// <param name="content">What it holds: nothing to make, a dialog, or a panel.</param>
    /// <param name="ok">The button that accepts.</param>
    /// <returns>The view.</returns>
    /// <exception cref="InvalidOperationException">The view cannot be made.</exception>
    private static BoundView View(int content, Button ok)
    {
        if (content == 0)
        {
            throw new InvalidOperationException("No view.");
        }

        var inner = new Column();
        inner.Add(ok);
        if (content == 1)
        {
            return new(inner, new SingleDisposable());
        }

        var dialog = new Dialog { Title = "Own" };
        dialog.Add(inner);
        return new(dialog, new SingleDisposable());
    }

    /// <summary>Shows the file chooser and uses it.</summary>
    /// <param name="folder">The folder it starts in.</param>
    /// <param name="steps">The steps.</param>
    /// <param name="setup">Chooses what is asked for.</param>
    /// <returns><see langword="true"/> when it answered at most once.</returns>
    private static bool Choose(string folder, Step[] steps, int setup)
    {
        using var window = new FakeWindow(Side, Side);
        using var column = new Column();
        var anchor = new Button { Text = "Open" };
        column.Add(anchor);
        using var loose = new Button();
        using var ui = UiWindow.Attach(window, column, new("Chooser", Side, Side));
        ui.Draw();
        var kinds = (setup % (1 + 1 + 1)) switch
        {
            0 => Array.Empty<FileFilter>(),
            1 => [new("Text", ["*.txt"])],
            _ => [new("Text", ["*.txt"]), new("Notes", ["*.md"])],
        };
        FilePickerRequest request = new(
            setup % Kinds == 0 ? string.Empty : folder,
            (setup & 1) == 0 ? null : Names[setup % Names.Length],
            (setup & (1 + 1)) != 0,
            (setup & (1 + 1 + 1 + 1)) != 0,
            (setup & Kinds) == 0 ? string.Empty : "Pick") { Filters = kinds };
        var answers = 0;
        _ = FileDialogViews.Show(loose, request).SubscribeSafe(static _ => { }, static _ => { });
        using var bare = new Column();
        var held = new Button();
        bare.Add(held);
        using var alone = ElementHost.Attach(bare, ui.Host.Look);
        using var drawn = FileDialogViews.Show(held, request).SubscribeSafe(static _ => { }, static _ => { });
        var asked = setup % (1 + 1) == 0 ? FileDialogViews.Show(anchor, request) : FileDialogs.ShowDrawn(ui.Host, request);
        using var subscription = asked.SubscribeSafe(_ => answers++, static _ => { });
        using var byWindow = setup % (1 + 1 + 1) == 0 ? FileDialogs.Show(ui, request).SubscribeSafe(static _ => { }, static _ => { }) : null;
        foreach (var step in steps)
        {
            Refusals.Allow(() => Use(ui, step));
            ui.Draw();
        }

        return answers <= 1;
    }

    /// <summary>Checks some files in a chooser that takes several, then accepts them or opens one of the rows.</summary>
    /// <param name="folder">The folder it starts in.</param>
    /// <param name="chosen">A bit for each file checked.</param>
    /// <param name="row">The row picked, which leaves the checks as they are.</param>
    /// <param name="opened">Whether the picked row is opened rather than the button clicked.</param>
    /// <returns><see langword="true"/> when the answer is the checked files, with the one opened, or there is none yet.</returns>
    private static bool ChooseSeveral(string folder, int chosen, int row, bool opened)
    {
        using var window = new FakeWindow(Side, Side);
        using var column = new Column();
        using var ui = UiWindow.Attach(window, column, new("Chooser", Side, Side));
        ui.Draw();
        List<string[]> answers = [];
        using var asked = FileDialogs.ShowDrawn(ui.Host, new(folder, null, true, false, "Pick")).SubscribeSafe(answers.Add, static _ => { });
        var parts = Parts(ui.Host.Dialog!);
        var list = parts.OfType<ListView>().First();
        for (var file = 0; file < Files; file++)
        {
            if ((chosen & (1 << file)) != 0)
            {
                list.Toggle(file);
            }
        }

        list.Choose(row);
        var wanted = chosen;
        if (opened)
        {
            list.Activate();
            wanted |= 1 << row;
        }
        else
        {
            Array.Find(parts.OfType<Button>().ToArray(), static button => button.IsDefault)!.Click();
        }

        string[] expected = [.. Enumerable.Range(0, Files).Where(file => (wanted & (1 << file)) != 0).Select(file => Path.Combine(folder, $"{(char)('a' + file)}.txt"))];
        return wanted == 0 ? answers.Count == 0 && ui.Host.Dialog is not null : answers is [var paths] && paths.SequenceEqual(expected);
    }

    /// <summary>Does one thing to the chooser.</summary>
    /// <param name="ui">The running tree.</param>
    /// <param name="step">The step.</param>
    private static void Use(UiWindow ui, Step step)
    {
        if (ui.Host.Dialog is not { } dialog)
        {
            return;
        }

        var parts = Parts(dialog);
        var list = parts.OfType<ListView>().First();
        var field = parts.OfType<TextField>().First();
        Button[] buttons = [.. parts.OfType<Button>()];
        switch (step.Kind)
        {
            case 0 or 1:
            {
                list.Choose((step.First % (list.Items.Count + 1)) - 1);
                break;
            }

            case 1 + 1:
            {
                list.Toggle(step.First % (list.Items.Count + 1));
                break;
            }

            case 1 + 1 + 1 or 1 + 1 + 1 + 1:
            {
                list.Activate();
                break;
            }

            case 1 + 1 + 1 + 1 + 1:
            {
                field.Text = step.Second % (1 + 1) == 0 ? string.Empty : Names[step.First % Names.Length];
                break;
            }

            case 1 + 1 + 1 + 1 + 1 + 1:
            {
                if (parts.OfType<ComboBox>().FirstOrDefault() is { } filters)
                {
                    filters.Choose(step.First % filters.Items.Count);
                }

                break;
            }

            case Kinds - (1 + 1):
            {
                // Half the time nothing is chosen, so accepting waits for a choice.
                list.Choose(step.Second % (1 + 1) == 0 ? -1 : step.First % (list.Items.Count + 1));
                field.Text = string.Empty;
                Array.Find(buttons, static button => button.IsDefault)!.Click();
                break;
            }

            case Kinds - 1 when step.Second % Kinds == 0:
            {
                ui.Host.CloseDialog();
                break;
            }

            default:
            {
                buttons[step.First % buttons.Length].Click();
                break;
            }
        }
    }

    /// <summary>Gets every element in a branch.</summary>
    /// <param name="root">The branch.</param>
    /// <returns>The elements.</returns>
    private static List<IElement> Parts(IElement root)
    {
        var parts = new List<IElement> { root };
        for (var i = 0; i < parts.Count; i++)
        {
            if (parts[i] is IPanel panel)
            {
                parts.AddRange(panel.Children);
            }
        }

        return parts;
    }

    /// <summary>One step.</summary>
    /// <param name="Kind">What happens.</param>
    /// <param name="First">Chooses a row or a name.</param>
    /// <param name="Second">Chooses the rest.</param>
    private sealed record Step(int Kind, int First, int Second);
}
