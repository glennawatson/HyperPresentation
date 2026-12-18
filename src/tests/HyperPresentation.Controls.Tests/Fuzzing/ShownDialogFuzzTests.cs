// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Binding;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;
using ReactiveUI.Primitives.Disposables;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes <see cref="ShownDialog"/>: taking it down closes the dialog, lets go of the bindings and empties the frame.</summary>
public sealed class ShownDialogFuzzTests
{
    /// <summary>The most bindings a view holds.</summary>
    private const int MostBindings = 8;

    /// <summary>The most other children a frame holds.</summary>
    private const int MostOthers = 4;

    /// <summary>Verifies that disposing lets every binding go once, takes the view's root out of the frame and keeps the frame's other children until the frame goes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Dispose_AnyViewAndFrame_LetsGoOfEverything()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, MostBindings], Gen.Bool, Gen.Int[0, MostOthers]).Sample(
            (bindings, framed, others) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var disposed = new int[1];
                var held = new MultipleDisposable();
                for (var i = 0; i < bindings; i++)
                {
                    held.Add(Scope.Create(disposed, static count => count[0]++));
                }

                var root = new Spacer();
                var dialog = new Dialog();
                var frame = framed ? new Dialog() : null;
                for (var i = 0; frame is not null && i < others; i++)
                {
                    frame.Add(new Spacer());
                }

                frame?.Add(root);
                var view = new BoundView(root, held);
                var shown = new ShownDialog(dialog, view, frame);
                shown.Dispose();
                shown.Dispose();
                return shown.Dialog == dialog && shown.View == view && shown.Frame == frame && disposed[0] == bindings && (frame is null || !frame.Children.Contains(root));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
