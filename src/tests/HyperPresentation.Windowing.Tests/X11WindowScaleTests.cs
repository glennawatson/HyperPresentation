// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Changes the desktop's resource text on the root window, which is how an X11 desktop says its display scale changed.</summary>
[NotInParallel]
public sealed class X11WindowScaleTests
{
    /// <summary>The root window property that holds the desktop's settings.</summary>
    private const string Resources = "RESOURCE_MANAGER";

    /// <summary>The number of pointer leaves four flushes bring.</summary>
    private const int Four = 4;

    /// <summary>The smallest change of scale the window follows.</summary>
    private const double ScaleStep = 0.01;

    /// <summary>The second of the two numbers in a property.</summary>
    private const int Two = 2;

    /// <summary>The dots per inch of a screen that is twice the usual size.</summary>
    private const double DoubleDpi = 192;

    /// <summary>The dots per inch of a screen that is one and a half times the usual size.</summary>
    private const double HalfAgainDpi = 144;

    /// <summary>Verifies a window follows a new Xft.dpi, tells the app with a resize, and ignores a repeat of the same setting.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Window_FollowsANewDpi()
    {
        using var harness = await X11WindowHarness.StartAsync();
        try
        {
            // A desktop may already run at the scale of the first choice, which would make it no change at all.
            await Assert.That(harness.Settle()).IsTrue();
            var dpi = Math.Abs(DisplayScale.FromDpi(DoubleDpi) - harness.Window.Scale) < ScaleStep ? HalfAgainDpi : DoubleDpi;
            var text = string.Create(CultureInfo.InvariantCulture, $"Xft.dpi:\t{dpi}\n");
            harness.Peer.SetRootText(Resources, text);

            // The server may report other things about the window meanwhile, so only the reports of a new size count.
            await Assert.That(harness.PumpUntil(() => Resizes(harness) > 0)).IsTrue();
            var scale = harness.Window.Scale;
            harness.Peer.SetRootText(Resources, text);
            await Assert.That(harness.Flush()).IsTrue();

            await Assert.That(scale).IsEqualTo(DisplayScale.FromDpi(dpi));
            await Assert.That(Resizes(harness)).IsEqualTo(1);
        }
        finally
        {
            harness.Peer.RemoveRootProperty(Resources);
        }
    }

    /// <summary>Verifies resource text with no dpi, and a property that is not text, leave the scale alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Window_IgnoresResourcesWithoutADpi()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var before = harness.Window.Scale;
        try
        {
            await Assert.That(harness.Settle()).IsTrue();

            // The window reads the property as it is when it handles the change, so each change is handled before the next is made.
            harness.Peer.SetRootText(Resources, "Xft.antialias:\t1\n");
            await Assert.That(harness.Flush()).IsTrue();
            harness.Peer.SetRootNumbers(Resources, [1, Two]);
            await Assert.That(harness.Flush()).IsTrue();
            harness.Peer.RemoveRootProperty(Resources);
            await Assert.That(harness.Flush()).IsTrue();
            harness.Peer.SetRootText("SOME_OTHER_PROPERTY", "Xft.dpi:\t192\n");
            await Assert.That(harness.Flush()).IsTrue();

            await Assert.That(harness.Events.Count).IsEqualTo(Four);
            await Assert.That(harness.Window.Scale).IsEqualTo(before);
        }
        finally
        {
            harness.Peer.RemoveRootProperty("SOME_OTHER_PROPERTY");
        }
    }

    /// <summary>Verifies a window opened after the desktop set a dpi starts at that scale and grows its first size with it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Window_StartsAtTheDesktopsDpi()
    {
        using var harness = await X11WindowHarness.StartAsync();
        try
        {
            harness.Peer.SetRootText(Resources, "Xft.dpi:\t144\n");
            using var window = new X11Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge(), null, harness.Name);

            await Assert.That(window.Scale).IsEqualTo(DisplayScale.FromDpi(HalfAgainDpi));
            await Assert.That(window.ClientSize.Width).IsGreaterThan(0);
        }
        finally
        {
            harness.Peer.RemoveRootProperty(Resources);
        }
    }

    /// <summary>Counts the reports of a new size, which is how the window says its scale changed.</summary>
    /// <param name="harness">The harness.</param>
    /// <returns>The number of reports.</returns>
    private static int Resizes(X11WindowHarness harness) => harness.Events.Count(static found => found.Kind == WindowEventKind.Resized);
}
