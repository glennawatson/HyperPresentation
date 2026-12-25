// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Platform.Browser.Tests;

/// <summary>Checks the values read from the page: event records, the canvas's size and scale, the person's preferences, and what the browser is like.</summary>
public sealed class BrowserPageValuesTests
{
    /// <summary>A width the page reports.</summary>
    private const double Width = 640.9;

    /// <summary>A height the page reports.</summary>
    private const double Height = 480.2;

    /// <summary>The whole pixels of <see cref="Width"/>.</summary>
    private const int WholeWidth = 640;

    /// <summary>The whole pixels of <see cref="Height"/>.</summary>
    private const int WholeHeight = 480;

    /// <summary>A scale the page reports.</summary>
    private const double Scale = 1.25;

    /// <summary>The first value of the wheel record.</summary>
    private const double WheelAcross = 1;

    /// <summary>The second value of the wheel record.</summary>
    private const double WheelUp = -1;

    /// <summary>The third value of the wheel record.</summary>
    private const double WheelThird = 0.5;

    /// <summary>The fourth value of the wheel record.</summary>
    private const double WheelFourth = 8;

    /// <summary>The fifth value of the wheel record.</summary>
    private const double WheelFifth = 9;

    /// <summary>The locale the page reports.</summary>
    private const string Locale = "en-AU";

    /// <summary>The numbers of one record: a wheel event and its five values.</summary>
    private static readonly double[] WheelRecord = [(double)BrowserEventKind.Wheel, WheelAcross, WheelUp, WheelThird, WheelFourth, WheelFifth];

    /// <summary>Verifies that a record is read as its kind and five values, and that a short one is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Event_ReadsItsKindAndValues()
    {
        var read = BrowserEvent.Read(WheelRecord);

        await Assert.That(read).IsEqualTo(new(BrowserEventKind.Wheel, WheelAcross, WheelUp, WheelThird, WheelFourth, WheelFifth));
        await Assert.That(static () => BrowserEvent.Read(WheelRecord.AsSpan(1))).Throws<ArgumentException>();
    }

    /// <summary>Verifies that a kind the toolkit does not know, and a number that is no kind at all, are read as none.</summary>
    /// <param name="kind">The number the page wrote for the kind.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0D)]
    [Arguments(-1D)]
    [Arguments(22D)]
    [Arguments(double.NaN)]
    [Arguments(double.PositiveInfinity)]
    [Arguments(double.MinValue)]
    public async Task Event_UnknownKindIsNone(double kind) =>
        await Assert.That(BrowserEvent.Read([kind, 0, 0, 0, 0, 0]).Kind).IsEqualTo(BrowserEventKind.None);

    /// <summary>Verifies that any six numbers are read as a kind the toolkit knows, with the values as they were written.</summary>
    [Test]
    [Category("Fuzz")]
    public void Event_AnyNumbers_ReadsAKnownKind() =>
        Gen.Double.Array[BrowserEvent.Length].Sample(
            static record =>
            {
                var read = BrowserEvent.Read(record);

                // The bits are compared, so a value that is not a number still counts as the one written.
                return Enum.IsDefined(read.Kind)
                    && BitConverter.DoubleToInt64Bits(read.First) == BitConverter.DoubleToInt64Bits(record[1])
                    && BitConverter.DoubleToInt64Bits(read.Fifth) == BitConverter.DoubleToInt64Bits(record[^1]);
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Verifies that a size is cut to whole pixels of at least one, and a scale that is no scale becomes 1.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Metrics_KeepASizeAndScaleThatCanBeDrawn()
    {
        await Assert.That(BrowserMetrics.From(Width, Height, Scale)).IsEqualTo(new(new(WholeWidth, WholeHeight), Scale));
        await Assert.That(BrowserMetrics.From(0, -Height, 0)).IsEqualTo(new(new(1, 1), 1));
        await Assert.That(BrowserMetrics.From(double.NaN, Height, double.NaN).Scale).IsEqualTo(1);
        await Assert.That(BrowserMetrics.From(Width, Height, double.PositiveInfinity).Scale).IsEqualTo(1);
        await Assert.That(BrowserMetrics.From(Width, Height, -Scale).Scale).IsEqualTo(1);
    }

    /// <summary>Verifies that any numbers the page could report give a size and a scale that can be drawn.</summary>
    [Test]
    [Category("Fuzz")]
    public void Metrics_AnyNumbers_CanBeDrawn() =>
        Gen.Select(Gen.Double, Gen.Double, Gen.Double).Sample(
            static (width, height, scale) =>
            {
                var metrics = BrowserMetrics.From(width, height, scale);
                return metrics.Size is { Width: >= 1, Height: >= 1 } && metrics.Scale > 0 && double.IsFinite(metrics.Scale);
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Verifies that the page's media queries and locale become the person's preferences.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Preferences_ComeFromThePage()
    {
        var dark = BrowserPreferences.From(dark: true, contrast: true, reducedMotion: false, Locale);
        var light = BrowserPreferences.From(dark: false, contrast: false, reducedMotion: true, Locale);

        await Assert.That(dark).IsEqualTo(new(SystemTheme.Dark, true, false, 1, Locale, false));
        await Assert.That(light).IsEqualTo(new(SystemTheme.Light, false, true, 1, Locale, false));
    }

    /// <summary>Verifies that a browser on an Apple system follows the Mac's keys, any other follows Windows', and both draw with WebGL.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Traits_FollowTheSystemTheBrowserIsOn()
    {
        await Assert.That(BrowserTraits.For(apple: true)).IsEqualTo(new(InputConventions.MacOS, RenderBackendKind.WebGl));
        await Assert.That(BrowserTraits.For(apple: false)).IsEqualTo(new(InputConventions.Windows, RenderBackendKind.WebGl));
    }

    /// <summary>Verifies that the monitor publishes preferences only when they change, and nothing of sleep or sign out, which a page is not told.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Monitor_PublishesOnlyAChange()
    {
        var first = BrowserPreferences.From(dark: false, contrast: false, reducedMotion: false, Locale);
        var second = BrowserPreferences.From(dark: true, contrast: false, reducedMotion: false, Locale);
        var monitor = new BrowserSystemMonitor(first);
        var changes = new List<SystemPreferences>();
        var notices = 0;
        var ended = false;
        using var changed = monitor.PreferencesChanged.Subscribe(changes.Add, () => ended = true);
        using var suspending = monitor.Suspending.SubscribeSafe(_ => notices++);
        using var resumed = monitor.Resumed.SubscribeSafe(_ => notices++);
        using var ending = monitor.SessionEnding.SubscribeSafe(_ => notices++);
        monitor.Update(first with { });
        monitor.Update(second);
        monitor.Update(second);
        monitor.Dispose();

        await Assert.That(changes).IsEquivalentTo([second]);
        await Assert.That(monitor.Preferences).IsEqualTo(second);
        await Assert.That(notices).IsEqualTo(0);
        await Assert.That(ended).IsTrue();
        await Assert.That(() => monitor.Update(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => new BrowserSystemMonitor(null!)).Throws<ArgumentNullException>();
    }
}
