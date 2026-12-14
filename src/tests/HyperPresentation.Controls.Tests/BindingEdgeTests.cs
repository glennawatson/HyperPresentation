// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Binding;
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the binding helpers when what they reach for is missing: no window, no path subscription and no text.</summary>
public sealed class BindingEdgeTests
{
    /// <summary>Verifies that text cannot be copied from a tree that is in no window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Copy_OutsideAWindow_GivesFalse()
    {
        using var loose = new Label();
        var answers = new List<bool>();

        using var copy = ClipboardViews.Copy(loose, "text").SubscribeSafe(answers.Add);

        await Assert.That(answers).IsEquivalentTo([false]);
    }

    /// <summary>Verifies that a registration made without a path takes its handler off and can be disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Registration_WithoutASource_Disposes()
    {
        var handler = new CountingDisposable();
        var registration = new InteractionRegistration<string>(_ => handler, static _ => { });
        registration.Answer("first");

        registration.Dispose();

        using (Assert.Multiple())
        {
            await Assert.That(handler.Disposals).IsEqualTo(1);
            await Assert.That(registration.Current).IsNull();
        }
    }

    /// <summary>Verifies that an item with no text makes an empty row.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ItemWithoutText_MakesAnEmptyRow()
    {
        using var list = new ListView();
        using var rows = ItemLists.Bind(list, Signal.Return<IEnumerable<string?>?>(["kept", "blank"]), static item => item == "blank" ? null : item, static _ => { });

        await Assert.That(list.Items).IsEquivalentTo(["kept", string.Empty]);
    }
}
