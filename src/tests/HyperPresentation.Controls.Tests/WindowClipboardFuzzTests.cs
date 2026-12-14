// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests;

/// <summary>Fuzzes the clipboard a window gives its controls: any text set through it reaches the window and reads back unchanged.</summary>
public sealed class WindowClipboardFuzzTests
{
    /// <summary>The stand-in window's width.</summary>
    private const int Width = 64;

    /// <summary>The stand-in window's height.</summary>
    private const int Height = 48;

    /// <summary>Verifies that any text set through the clipboard is what the window holds and what the clipboard reads back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyText_RoundTripsThroughTheWindow()
    {
        var checkedCases = 0;
        Gen.String.Sample(
            text =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var window = new FakeWindow(Width, Height);
                var clipboard = new WindowClipboard(window);
                var emptyAtFirst = clipboard.GetText() is null;
                clipboard.SetText(text);
                return emptyAtFirst && window.ClipboardText == text && clipboard.GetText() == text;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
