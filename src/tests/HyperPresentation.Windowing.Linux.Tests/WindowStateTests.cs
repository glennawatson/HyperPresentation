// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using CsCheck;
using HyperPresentation.Platform.Linux.Wayland;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the window state events and how the Wayland and X11 layers read the states from their protocols.</summary>
public sealed class WindowStateTests
{
    /// <summary>The size of an XEvent union in bytes.</summary>
    private const int XEventSize = 192;

    /// <summary>The offset of the window in an XPropertyEvent.</summary>
    private const int PropertyWindowOffset = 32;

    /// <summary>The offset of the property in an XPropertyEvent.</summary>
    private const int PropertyAtomOffset = 40;

    /// <summary>The XEvent type of a focus gain.</summary>
    private const int FocusInType = 9;

    /// <summary>The XEvent type of a focus loss.</summary>
    private const int FocusOutType = 10;

    /// <summary>The XEvent type of a property change.</summary>
    private const int PropertyNotifyType = 28;

    /// <summary>The XEvent type of a key press, which is no focus change.</summary>
    private const int KeyPressType = 2;

    /// <summary>The window the property test uses.</summary>
    private const long PropertyWindow = 77;

    /// <summary>The property the property test uses.</summary>
    private const long PropertyAtom = 88;

    /// <summary>The xdg_toplevel state of a window that is being resized, which this layer does not report.</summary>
    private const uint ResizingState = 3;

    /// <summary>Verifies the states put into an event come back out of it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task StateEvent_RoundTripsTheStates()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Bool, Gen.Bool, Gen.Bool, WindowStateEvents.Of).Sample(
            states =>
            {
                checkedCases++;
                var read = WindowStateEvents.TryRead(WindowStateEvents.Changed(states), out var back);
                return read && back == states;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies an event of another kind is no state change.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryRead_AnotherKind_IsRefused()
    {
        var read = WindowStateEvents.TryRead(new(WindowEventKind.Exposed, 0, 0, (uint)WindowStates.Active, 0), out var states);

        await Assert.That(read).IsFalse();
        await Assert.That(states).IsEqualTo(WindowStates.None);
    }

    /// <summary>Verifies each xdg_toplevel state value sets its own flag, and a state this layer does not report sets none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WaylandToplevelStates_Add_NamesEachState()
    {
        var maximized = WaylandToplevelStates.Add(WindowStates.None, WaylandToplevelStates.Maximized);
        var fullScreen = WaylandToplevelStates.Add(WindowStates.None, WaylandToplevelStates.FullScreen);
        var active = WaylandToplevelStates.Add(WindowStates.None, WaylandToplevelStates.Activated);
        var resizing = WaylandToplevelStates.Add(WindowStates.Maximized, ResizingState);

        await Assert.That(maximized).IsEqualTo(WindowStates.Maximized);
        await Assert.That(fullScreen).IsEqualTo(WindowStates.FullScreen);
        await Assert.That(active).IsEqualTo(WindowStates.Active);
        await Assert.That(resizing).IsEqualTo(WindowStates.Maximized);
    }

    /// <summary>Verifies adding states in any order, with any other values, gives the same flags.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task WaylandToplevelStates_Add_IgnoresOrderAndUnknownValues()
    {
        var checkedCases = 0;
        Gen.UInt.Array[0, 8].Sample(
            values =>
            {
                checkedCases++;
                var forward = WindowStates.None;
                foreach (var value in values)
                {
                    forward = WaylandToplevelStates.Add(forward, value);
                }

                var backward = WindowStates.None;
                for (var i = values.Length - 1; i >= 0; i--)
                {
                    backward = WaylandToplevelStates.Add(backward, values[i]);
                }

                return forward == backward;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies focus gain and loss events are read, and other events are not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task X11EventBytes_TryReadFocus_ReadsGainAndLoss()
    {
        var gain = X11EventBytes.TryReadFocus(Event(FocusInType), out var gained);
        var loss = X11EventBytes.TryReadFocus(Event(FocusOutType), out var lost);
        var other = X11EventBytes.TryReadFocus(Event(KeyPressType), out _);

        await Assert.That(gain).IsTrue();
        await Assert.That(gained).IsTrue();
        await Assert.That(loss).IsTrue();
        await Assert.That(lost).IsFalse();
        await Assert.That(other).IsFalse();
    }

    /// <summary>Verifies a property change is read with its window and property, and bytes of any other event are refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task X11EventBytes_TryReadPropertyChange_ReadsWindowAndProperty()
    {
        var raw = Event(PropertyNotifyType);
        MemoryMarshal.Write(raw.AsSpan(PropertyWindowOffset), PropertyWindow);
        MemoryMarshal.Write(raw.AsSpan(PropertyAtomOffset), PropertyAtom);

        var read = X11EventBytes.TryReadPropertyChange(raw, out var window, out var atom);
        var other = X11EventBytes.TryReadPropertyChange(Event(KeyPressType), out _, out _);
        var shortRead = X11EventBytes.TryReadPropertyChange(raw.AsSpan(0, XEventSize - 1), out _, out _);

        await Assert.That(read).IsTrue();
        await Assert.That(window).IsEqualTo(PropertyWindow);
        await Assert.That(atom).IsEqualTo(PropertyAtom);
        await Assert.That(other).IsFalse();
        await Assert.That(shortRead).IsFalse();
    }

    /// <summary>Verifies whatever bytes arrive, the focus and property readers answer without throwing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task X11EventBytes_FocusAndPropertyReaders_AnyBytes_NeverThrow()
    {
        var checkedCases = 0;
        Gen.Byte.Array[0, XEventSize].Sample(
            raw =>
            {
                checkedCases++;
                var focus = X11EventBytes.TryReadFocus(raw, out _);
                var property = X11EventBytes.TryReadPropertyChange(raw, out _, out _);
                return !(focus && property);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Makes the bytes of an event of one type.</summary>
    /// <param name="type">The XEvent type.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Event(int type)
    {
        var raw = new byte[XEventSize];
        MemoryMarshal.Write(raw, type);
        return raw;
    }
}
