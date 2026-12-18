// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Binding;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes <see cref="DialogShow"/> over anchors in and out of a window.</summary>
public sealed class DialogShowFuzzTests
{
    /// <summary>The side of the window.</summary>
    private const int Side = 300;

    /// <summary>Verifies that a subscription shows a dialog from an anchor in a window and answers how it closed, and reports an error otherwise.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Subscribe_AnyAnchor_ShowsOrReportsAnError()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Bool, Gen.Bool, Gen.Bool).Sample(
            (inWindow, fails, accept) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var window = new FakeWindow(Side, Side);
                using var column = new Column();
                var anchor = new Button();
                column.Add(anchor);
                using var loose = new Button();
                using var ui = UiWindow.Attach(window, column, new("Dialogs", Side, Side));
                ui.Draw();
                var answers = new List<bool>();
                var errors = new List<Exception>();
                var show = new DialogShow(
                    inWindow ? anchor : loose,
                    () => fails ? throw new InvalidOperationException("No view.") : new BoundView(new Dialog(), new MultipleDisposable()));
                using var observer = new Signal<bool>();
                using var listening = observer.SubscribeSafe(answers.Add, errors.Add);
                using var shown = show.Subscribe(observer);
                var opened = ui.Host.Dialog;
                if (accept)
                {
                    opened?.Accept();
                }
                else
                {
                    opened?.Close();
                }

                var works = inWindow && !fails;
                return (opened is not null) == works && (works ? answers is [var only] && only == accept && errors.Count == 0 : answers.Count == 0 && errors.Count == 1);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }
}
