// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using CsCheck;
using HyperPresentation.Platform.Linux;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using LinuxNative = HyperPresentation.Platform.Linux.X11.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Fuzz tests of what the windows answer about themselves, and of the paths taken when a server offers less than usual.</summary>
public sealed class LinuxWindowStateFuzzTests
{
    /// <summary>The bytes of an X event.</summary>
    private const int EventBytes = 192;

    /// <summary>The place of the display in a key event.</summary>
    private const int DisplayAt = 24;

    /// <summary>The place of the key code in a key event.</summary>
    private const int CodeAt = 84;

    /// <summary>The <c>KeyPress</c> event type.</summary>
    private const int KeyPress = 2;

    /// <summary>The lowest key code a server uses.</summary>
    private const int LowestCode = 8;

    /// <summary>The first printing character.</summary>
    private const uint FirstPrinting = 0x20;

    /// <summary>A key code no layout of the test server uses.</summary>
    private const int SpareCode = 250;

    /// <summary>The key symbol of the dead acute accent.</summary>
    private const nint DeadAcute = 0xFE51;

    /// <summary>The bits in each item of a property that holds bytes.</summary>
    private const int ByteBits = 8;

    /// <summary>Verifies a size can be drawn exactly when both sides are within the largest a window can be.</summary>
    [Test]
    public void Sizes_CanBeDrawnOnlyWithinTheLargestSide()
    {
        var side = Gen.OneOf(Gen.Int, Gen.Int[-1, 1], Gen.Int[WindowSizes.LargestSide - 1, WindowSizes.LargestSide + 1]);

        Gen.Select(side, side, static (width, height) => new Sides(width, height))
            .Sample(
                static sides => WindowSizes.CanDraw(sides.Width, sides.Height)
                    == (sides.Width >= 0 && sides.Height >= 0 && sides.Width <= WindowSizes.LargestSide && sides.Height <= WindowSizes.LargestSide),
                iter: FuzzCounts.Iterations);
    }

    /// <summary>Verifies the longest request is the extended one when the server has it, and the core one when it does not.</summary>
    [Test]
    public void RequestUnits_PreferTheExtendedLength() =>
        Gen.Select(Gen.OneOf(Gen.Const(0L), Gen.Long[1, int.MaxValue]), Gen.Long[1, ushort.MaxValue], static (extended, core) => new Lengths(extended, core))
            .Sample(
                static lengths => X11PropertyUnits.Units(lengths.Extended, lengths.Core) == (lengths.Extended == 0 ? lengths.Core : lengths.Extended),
                iter: FuzzCounts.Iterations);

    /// <summary>Verifies transfers another program stopped taking are forgotten once they are old, and kept until then.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Transfers_LeftStanding_AreForgottenWhenOld()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var sends = new X11IncrementalSends(harness.Peer.Display, (nint)harness.Window.NativeHandle);
        var peer = harness.Peer;
        var requestor = peer.Window;

        Gen.Int[1, LowestCode].Sample(
            properties =>
            {
                for (var property = 1; property <= properties; property++)
                {
                    sends.Write(requestor, property, 1, new byte[sends.PieceBytes + 1]);
                }

                // A transfer to another window goes on too, so ending the first one looks past it.
                sends.Write(peer.Root, 1, 1, new byte[sends.PieceBytes + 1]);
                sends.Forget(Environment.TickCount64);
                var kept = sends.Count - 1;

                // One transfer ends while the others to the same window go on.
                _ = sends.Continue(requestor, 1);
                _ = sends.Continue(requestor, 1);
                _ = sends.Continue(requestor, 1);
                var left = sends.Count - 1;
                sends.Forget(long.MaxValue);
                _ = peer.Drain();
                return kept == properties && left == properties - 1 && sends.Count == 0;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);
    }

    /// <summary>Verifies a property is read back with the format and bytes it was written with.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task APropertyValue_HoldsWhatWasWritten()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var peer = harness.Peer;
        var property = peer.Atom("HYPERPRESENTATION_VALUE");
        var type = peer.Atom("UTF8_STRING");

        Gen.Byte.Array[0, EventBytes].Sample(
            bytes =>
            {
                _ = LinuxNative.XChangeProperty(peer.Display, peer.Window, property, type, ByteBits, 0, bytes, bytes.Length);
                var read = X11Property.Read(peer.Display, peer.Window, property, EventBytes, false, 0);
                return read is { Format: ByteBits } value && value.Data.AsSpan().SequenceEqual(bytes)
                    && value.Type == type && value == new X11PropertyValue(value.Format, value.Data) { Type = type };
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);
    }

    /// <summary>Verifies a request too short to be read is not answered.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Clipboard_AShortRequest_IsNotAnswered()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var peer = harness.Peer;
        var atoms = new X11ClipboardAtoms(peer.Atom("CLIPBOARD"), peer.Atom("TARGETS"), peer.Atom("UTF8_STRING"), peer.Atom("HYPERPRESENTATION_PASTE"));
        var clipboard = new X11Clipboard(peer.Display, peer.Window, atoms);
        clipboard.SetPayload(SelectionPayload.Files([]));

        // A selection that nothing owns, so it is asked for and refused.
        var nobody = new X11Clipboard(peer.Display, peer.Window, atoms with { Clipboard = peer.Atom("HYPERPRESENTATION_NOBODY") });

        Gen.Byte.Array[0, EventBytes - 1].Sample(
            raw => !clipboard.Answer(raw) && clipboard.GetFiles() is null && nobody.Read("image/png") is null,
            iter: FuzzCounts.CostlyIterations,
            threads: 1);
    }

    /// <summary>Verifies a window with no input method takes no focus or spot, and types from Xlib's key symbols.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Typing_WithNoInputMethod_UsesTheKeySymbol()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var display = harness.Peer.Display;
        using var method = new X11InputMethod(static _ => 0, display, harness.Peer.Window);
        List<TypedCharacter> typed = [];
        using var events = new ReactiveUI.Primitives.Signals.Signal<TypedCharacter>();
        using var watch = events.SubscribeSafe(typed.Add);

        Gen.Select(Gen.Int[LowestCode, byte.MaxValue], Gen.Bool, static (code, focused) => new Key(code, focused))
            .Sample(
                key =>
                {
                    Span<byte> raw = stackalloc byte[EventBytes];
                    raw.Clear();
                    MemoryMarshal.Write(raw, KeyPress);
                    MemoryMarshal.Write(raw[DisplayAt..], display);
                    MemoryMarshal.Write(raw[CodeAt..], key.Code);
                    typed.Clear();
                    method.SetFocus(key.Focused);
                    var spot = method.SetSpot(key.Code, key.Code);
                    var taken = method.TryType(raw, events) || method.Filter(raw);
                    method.Type(raw, events);
                    return !method.IsOpen && !spot && !taken && typed.TrueForAll(static found => found.Character.Value >= FirstPrinting);
                },
                iter: FuzzCounts.Iterations,
                threads: 1);
    }

    /// <summary>Verifies a dead key is kept by the input method, and types nothing until the next key.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Typing_ADeadKey_TypesNothing()
    {
        using var harness = await X11WindowHarness.StartAsync();
        _ = X11KeyboardNative.XChangeKeyboardMapping(harness.Peer.Display, SpareCode, 1, [DeadAcute], 1);
        _ = LinuxNative.XFlush(harness.Peer.Display);
        harness.Window.Show();
        _ = harness.Settle();
        var before = harness.Events.Count;

        harness.Peer.SendInput((nint)harness.Window.NativeHandle, new(KeyPress, 0, 0, 0, SpareCode));
        _ = harness.Flush();

        await Assert.That(harness.Events.Skip(before).Any(static found => found.Name == nameof(IPlatformWindow.TextInput))).IsFalse();
    }

    /// <summary>Verifies both kinds of window answer for their states and streams whatever text cursor they are given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Windows_AnswerForTheirStates()
    {
        using var x11 = await X11WindowHarness.StartAsync();
        using var wayland = WaylandWindowHarness.Start();
        using var drops = wayland.Window.Drops.Subscribe(static _ => { });

        Gen.Select(Gen.Int, Gen.Int, static (x, y) => new Sides(x, y))
            .Sample(
                place =>
                {
                    wayland.Window.SetTextInputArea(new(place.Width, place.Height, 1, 1));
                    return !wayland.Window.IsFullScreen && !wayland.Window.IsActive && !x11.Window.IsActive && wayland.Flush();
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);
    }

    /// <summary>Two sides of a size, or a place.</summary>
    /// <param name="Width">The first.</param>
    /// <param name="Height">The second.</param>
    private sealed record Sides(int Width, int Height);

    /// <summary>The request lengths a server reports.</summary>
    /// <param name="Extended">The extended length.</param>
    /// <param name="Core">The core length.</param>
    private sealed record Lengths(long Extended, long Core);

    /// <summary>A key press.</summary>
    /// <param name="Code">The key code.</param>
    /// <param name="Focused">Whether the method is told it has focus.</param>
    private sealed record Key(int Code, bool Focused);
}
