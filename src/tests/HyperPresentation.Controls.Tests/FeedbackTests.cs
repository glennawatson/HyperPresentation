// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using static HyperPresentation.Controls.Tests.HostInput;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the feedback parts: unknown progress, the meter's colours, toasts and popovers.</summary>
public sealed class FeedbackTests
{
    /// <summary>The viewport's width.</summary>
    private const int Width = 640;

    /// <summary>The viewport's height.</summary>
    private const int Height = 400;

    /// <summary>The toast's words.</summary>
    private const string SavedText = "Saved";

    /// <summary>The meter's level past its critical mark.</summary>
    private const double Full = 0.95;

    /// <summary>The meter's critical mark.</summary>
    private const double CriticalMark = 0.9;

    /// <summary>The meter's warning mark.</summary>
    private const double WarningMark = 0.7;

    /// <summary>The pixels into the meter's fill a colour is read at.</summary>
    private const int Inset = 6;

    /// <summary>Verifies that a progress bar of unknown progress asks for frames, and holds still with motion reduced.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnknownProgress_AnimatesUnlessMotionIsReduced()
    {
        using var frame = new CpuFrame(Width, Height);
        var column = new Column();
        column.Add(new ProgressBar { IsIndeterminate = true });
        using var host = Host(frame, column);

        Paint(frame, host);
        var moving = host.IsAnimating;
        host.Look = host.Look with { ReduceMotion = true };
        Paint(frame, host);

        await Assert.That(moving).IsTrue();
        await Assert.That(host.IsAnimating).IsFalse();
    }

    /// <summary>Verifies that a meter past its critical mark is drawn in the error colour.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Meter_ShowsTheLevelsColour()
    {
        using var frame = new CpuFrame(Width, Height);
        var meter = new Meter { Value = Full, Warning = WarningMark, Critical = CriticalMark };
        var column = new Column();
        column.Add(meter);
        using var host = Host(frame, column);

        Paint(frame, host);
        var bounds = meter.Bounds;
        var pixel = frame.Pixel((int)bounds.X + Inset, (int)(bounds.Y + (bounds.Height / (1 + 1))));

        await Assert.That(pixel).IsEqualTo(host.Look.Palette.Window.NegativeForeground | 0xFF000000U);
    }

    /// <summary>Verifies that a toast is spoken to screen readers, drawn, and taken down once its time is up.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Toast_IsSpokenAndExpires()
    {
        using var frame = new CpuFrame(Width, Height);
        var column = new Column();
        column.Add(new Label { Text = "Body" });
        using var host = Host(frame, column);
        var time = new SteppedTime();
        host.Time = time;
        using var readers = ElementAccessibility.Attach(host);
        var spoken = new List<string?>();
        using var watch = readers.Changes.SubscribeSafe(change => spoken.Add(change.Kind == AccessibleChangeKind.Announcement ? change.Message : null));

        host.ShowToast(SavedText, InfoKind.Success);
        Paint(frame, host);
        var shown = host.Toast;
        var early = host.ExpireToast();
        time.Advance(TimeSpan.FromMinutes(1));
        var late = host.ExpireToast();

        await Assert.That(shown?.Text).IsEqualTo(SavedText);
        await Assert.That(spoken).Contains(SavedText);
        await Assert.That(early).IsFalse();
        await Assert.That(late).IsTrue();
        await Assert.That(host.Toast).IsNull();
    }

    /// <summary>Verifies that a toast running out after the host is disposed is taken down without asking for a frame.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Toast_RunningOutAfterDispose_IsTakenDown()
    {
        using var frame = new CpuFrame(Width, Height);
        var host = Host(frame, new Column());
        var time = new SteppedTime();
        host.Time = time;
        host.ShowToast(SavedText, InfoKind.Success);
        host.Dispose();
        time.Advance(TimeSpan.FromMinutes(1));
        var taken = host.ExpireToast();

        await Assert.That(taken).IsTrue();
        await Assert.That(host.Toast).IsNull();
    }

    /// <summary>Verifies that a popover opens under its button with the keyboard, and Escape closes it, signals, and gives the keyboard back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Popover_OpensUnderItsButtonAndEscapeCloses()
    {
        using var frame = new CpuFrame(Width, Height);
        var button = new Button { Text = "Zoom" };
        var column = new Column();
        column.Add(button);
        using var host = Host(frame, column);
        var field = new TextField { Text = "100%" };
        var popover = new Popover();
        popover.Add(field);
        var closed = 0;
        using var watch = popover.Closed.SubscribeSafe(_ => closed++);
        host.Focus(button);

        host.ShowPopover(popover, button);
        Paint(frame, host);
        var below = popover.Bounds.Y >= button.Bounds.Bottom;
        _ = ElementInput.Handle(host, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Tab, 0));
        var typing = host.Focused;
        _ = ElementInput.Handle(host, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Escape, 0));

        await Assert.That(below).IsTrue();
        await Assert.That(typing).IsEqualTo(field);
        await Assert.That(host.Popup).IsNull();
        await Assert.That(closed).IsEqualTo(1);
        await Assert.That(host.Focused).IsEqualTo(button);
    }

    /// <summary>Makes a host.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="content">The content.</param>
    /// <returns>The host.</returns>
    private static ElementHost Host(CpuFrame frame, IElement content) => HostInput.Laid(frame, content, Width, Height);

    /// <summary>A clock the test moves by hand.</summary>
    private sealed class SteppedTime : TimeProvider
    {
        /// <summary>The ticks passed.</summary>
        private long _ticks;

        /// <inheritdoc/>
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        /// <inheritdoc/>
        public override long GetTimestamp() => _ticks;

        /// <summary>Moves the clock on.</summary>
        /// <param name="by">How far.</param>
        public void Advance(TimeSpan by) => _ticks += by.Ticks;
    }
}
