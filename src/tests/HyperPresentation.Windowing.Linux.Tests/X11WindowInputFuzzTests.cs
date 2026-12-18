// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using CsCheck;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Fuzz tests of what an X11 window answers and reads when another program sends it events.</summary>
public sealed class X11WindowInputFuzzTests
{
    /// <summary>The bytes of an X event.</summary>
    private const int EventBytes = 192;

    /// <summary>The place of the display in a key event.</summary>
    private const int DisplayAt = 24;

    /// <summary>The place of the modifier state in a key event.</summary>
    private const int StateAt = 80;

    /// <summary>The place of the key code in a key event.</summary>
    private const int CodeAt = 84;

    /// <summary>The <c>KeyPress</c> event type.</summary>
    private const int KeyPress = 2;

    /// <summary>The <c>ButtonRelease</c> event type.</summary>
    private const int ButtonRelease = 5;

    /// <summary>The <c>MotionNotify</c> event type.</summary>
    private const int MotionNotify = 6;

    /// <summary>The first printing character.</summary>
    private const uint FirstPrinting = 0x20;

    /// <summary>The lowest key code a server uses.</summary>
    private const int LowestCode = 8;

    /// <summary>Verifies any key event types a printing character or nothing, and nothing while a command key is held.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Text_AnyKeyEvent_IsPrintingOrNothing()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var display = harness.Peer.Display;

        Gen.Select(Gen.Int[LowestCode, byte.MaxValue], Gen.UInt[0, byte.MaxValue], static (code, state) => new Key(code, state))
            .Sample(
                key =>
                {
                    Span<byte> raw = stackalloc byte[EventBytes];
                    raw.Clear();
                    MemoryMarshal.Write(raw, KeyPress);
                    MemoryMarshal.Write(raw[DisplayAt..], display);
                    MemoryMarshal.Write(raw[StateAt..], key.State);
                    MemoryMarshal.Write(raw[CodeAt..], key.Code);
                    var typed = X11EventReader.TryReadText(raw, out var found);
                    var held = (X11Input.ToModifiers(key.State) & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)) != 0;
                    return typed ? !held && found.Kind == WindowEventKind.TextInput && found.Code >= FirstPrinting : found == default;
                },
                iter: FuzzCounts.Iterations,
                threads: 1);
    }

    /// <summary>Verifies a window answers for its states and streams, and keeps working, whatever pointer and drag events arrive.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Window_AnyEventsDuringADrag_StaysAlive()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var window = harness.Window;
        var target = (nint)window.NativeHandle;
        using var files = window.FileDrops.Subscribe(static _ => { });
        using var dropped = window.Drops.Subscribe(static _ => { });
        using var composing = window.Compositions.Subscribe(static _ => { });

        // A window takes the pointer for a drag only once it is on the screen.
        window.Show();
        _ = harness.Settle();

        Gen.Select(Gen.Int[0, 2], Gen.Int, Gen.Int, Gen.Bool, static (act, x, y, drag) => new Move(act, x, y, drag))
            .Sample(
                move =>
                {
                    if (move.Drags)
                    {
                        _ = window.StartFileDrag(["/tmp/fuzzed.pdf"]);
                    }

                    harness.Peer.SendInput(target, new(move.Act == 0 ? MotionNotify : ButtonRelease, move.X, move.Y, 0, 1));
                    harness.Peer.SendPlain(target, X11Clipboard.SelectionRequestType);
                    return harness.Flush() && window.ClientSize.Width > 0 && !(window.IsFullScreen && window.IsActive && window.ClientSize.IsEmpty);
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);
    }

    /// <summary>Verifies the clipboard reads the window's own copy, and gives nothing for a kind it does not hold.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Clipboard_OwnCopy_GivesOnlyWhatItHolds()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var window = harness.Window;

        Gen.String[Gen.Char['a', 'z'], 1, LowestCode].Sample(
            text =>
            {
                window.SetClipboardText(text);
                return window.GetClipboardText() == text && window.GetClipboardFiles() is null && window.GetClipboardImage(CancellationToken.None) is null;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);
    }

    /// <summary>A key event.</summary>
    /// <param name="Code">The key code.</param>
    /// <param name="State">The modifier state.</param>
    private sealed record Key(int Code, uint State);

    /// <summary>A pointer event during a drag.</summary>
    /// <param name="Act">Which event.</param>
    /// <param name="X">The place across.</param>
    /// <param name="Y">The place down.</param>
    /// <param name="Drags">Whether a drag is started first.</param>
    private sealed record Move(int Act, int X, int Y, bool Drags);
}
