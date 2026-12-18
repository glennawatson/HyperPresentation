// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Controls.KeyBindings;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes <see cref="FileDialogPaths"/>, <see cref="ColorDialogs"/>, <see cref="MessageDialogs"/>, <see cref="UiWindow"/>, its options and the sizes' scale.</summary>
public sealed class HostingMembersFuzzTests
{
    /// <summary>The side of the window.</summary>
    private const int Side = 400;

    /// <summary>The most patterns in a filter.</summary>
    private const int MostPatterns = 3;

    /// <summary>The largest scale a display is drawn at.</summary>
    private const double LargestScale = 4;

    /// <summary>Verifies that a chooser starts in a folder that exists and has a heading, an accepting button and a filter label for any request.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ChooserTexts_AnyRequest_AreNeverEmpty()
    {
        var checkedCases = 0;
        var folder = Path.GetTempPath();
        Gen.Select(Gen.String, Gen.String, Gen.Bool, Gen.Bool, Gen.String.Array[0, MostPatterns]).Sample(
            (asked, title, directories, save, patterns) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var request = new FilePickerRequest(asked, save ? title : null, false, directories, title);
                var start = FileDialogPaths.StartFolder(asked);
                var filter = FileDialogPaths.FormatFilter(new(title, patterns));
                var accept = (directories, save) switch
                {
                    (true, _) => "Choose",
                    (false, true) => "Save",
                    _ => "Open",
                };
                return Directory.Exists(start) && Path.IsPathFullyQualified(start)
                    && Path.GetFullPath(folder) == FileDialogPaths.StartFolder(folder)
                    && FileDialogPaths.TitleOf(request).Length > 0 && (title.Length == 0 || FileDialogPaths.TitleOf(request) == title)
                    && FileDialogPaths.AcceptLabel(request) == accept
                    && filter.StartsWith(title, StringComparison.Ordinal) && (patterns.Length == 0 ? filter == title : filter.EndsWith(')'));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that on a window with no dialogs of its own the colour and message choosers are drawn, and closing one answers as documented.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Show_AnyRequest_DrawsADialogAndClosingItAnswers()
    {
        var kinds = Enum.GetValues<MessageKind>();
        var buttons = Enum.GetValues<MessageButtons>();
        var checkedCases = 0;
        Gen.Select(Gen.String, Gen.UInt, Gen.Int[0, kinds.Length - 1], Gen.Int[0, buttons.Length - 1]).Sample(
            (text, color, kind, button) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var window = new FakeWindow(Side, Side);
                using var column = new Column();
                using var ui = UiWindow.Attach(window, column, new("Ask", Side, Side));
                ui.Draw();
                var colors = new List<uint>();
                var answers = new List<MessageResult>();
                var request = new MessageRequest(text, text, kinds[kind], buttons[button]);

                using var picking = ColorDialogs.Show(ui, text, color).SubscribeSafe(colors.Add);
                var colorShown = ui.Host.Dialog is not null;
                ui.Host.Dialog?.Close();
                using var asking = MessageDialogs.Show(ui, request).SubscribeSafe(answers.Add);
                var messageShown = ui.Host.Dialog is not null;
                ui.Host.Dialog?.Close();

                return colorShown && messageShown && colors.Count == 0 && answers is [var only] && only == request.Dismissed && ui.Host.Dialog is null;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a window keeps its options and platform and covers its screen as asked, and that options keep their media and shortcuts.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task WindowAndOptions_AnyValues_AreKept()
    {
        var checkedCases = 0;
        Gen.Select(Gen.String, Gen.Bool.Array[1, MostPatterns], Gen.Bool, Gen.Double[0, LargestScale]).Sample(
            (title, covering, bound, scale) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var bindings = new KeyBindingRegistry();
                var options = new UiWindowOptions(title, Side, Side) { KeyBindings = bound ? bindings : null };
                using var window = new FakeWindow(Side, Side);
                using var column = new Column();
                using var ui = UiWindow.Attach(window, column, options);
                var held = ui.Options == options && ui.Platform == window && options.KeyBindings == (bound ? bindings : null) && options.Media is null
                    && (options with { Media = null }) == options;
                foreach (var full in covering)
                {
                    ui.IsFullScreen = full;
                    held &= ui.IsFullScreen == full && ui.Host.IsFullScreen == full;
                }

                var metrics = ControlMetrics.For(scale);

                // A scale that is not a positive number is taken as one.
                return held && PainterRuns.Same(metrics.DisplayScale, scale > 0 ? scale : 1);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }
}
