// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that every kind of element can be disposed, and that a panel disposes its children.</summary>
public sealed class ElementDisposeTests
{
    /// <summary>Verifies that every kind of element that can be made without arguments, internal ones included, disposes cleanly, twice.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_EveryKindDisposesCleanly()
    {
        foreach (var make in ElementKindCatalogue.Disposable)
        {
            var element = make();
            element.Dispose();
            element.Dispose();
        }

        await Assert.That(ElementKindCatalogue.Disposable.Length).IsGreaterThanOrEqualTo(ElementKindCatalogue.All.Length);
    }

    /// <summary>Verifies a window and its host can be disposed more than once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_WindowAndHostAgain_DoesNothing()
    {
        using var window = new FakeWindow(1, 1);
        var ui = UiWindow.Attach(window, new Column(), new("Twice", 1, 1));

        ui.Dispose();
        ui.Dispose();
        ui.Host.Dispose();

        await Assert.That(ui.IsOpen).IsFalse();
    }
}
