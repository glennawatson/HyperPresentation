// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using CsCheck;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Windowing.Tests;

/// <summary>An input method that takes keys and gives nothing back is got round with Escape.</summary>
[NotInParallel]
public sealed class X11EscapeHatchTests
{
    /// <summary>The XEvent type of a key press.</summary>
    private const int KeyPress = 2;

    /// <summary>The XEvent type of a key release.</summary>
    private const int KeyRelease = 3;

    /// <summary>The key code of Escape on the test server.</summary>
    private const int EscapeKey = 9;

    /// <summary>The key code of the A key.</summary>
    private const int KeyA = 38;

    /// <summary>One wait for events.</summary>
    private const int PumpMilliseconds = 20;

    /// <summary>The longest a test waits.</summary>
    private const int LongestSeconds = 30;

    /// <summary>The kinds of thing an input method can do with one event.</summary>
    private const int Kinds = 16;

    /// <summary>The bit for a key press.</summary>
    private const int Press = 1;

    /// <summary>The bit for the Escape key.</summary>
    private const int Escape = 2;

    /// <summary>The bit for an event the method kept.</summary>
    private const int Taken = 4;

    /// <summary>The bit for a changed composition.</summary>
    private const int Answered = 8;

    /// <summary>A compose rule long enough that Escape presses vanish, as they do in a method that has stopped working.</summary>
    private const string SwallowsEscape = "<Escape> <Escape> <Escape> <Escape> <Escape> : \"x\"\n";

    /// <summary>The way round opens only after enough Escape presses in a row vanish with nothing shown, whatever else happens.</summary>
    [Test]
    [Category("Fuzz")]
    public void Opens_OnlyAfterEscapesVanishInARow() =>
        Gen.Int[0, Kinds - 1].Array[0, 40].Sample(static steps =>
        {
            var hatch = new X11EscapeHatch();
            var vanished = 0;
            foreach (var step in steps)
            {
                var press = (step & Press) != 0;
                var escape = (step & Escape) != 0;
                var taken = (step & Taken) != 0;
                var answered = (step & Answered) != 0;
                hatch.See(press, escape, taken, answered);
                if (answered)
                {
                    vanished = 0;
                }
                else if (press)
                {
                    vanished = escape && taken ? vanished + 1 : 0;
                }

                if (hatch.IsOpen != vanished >= X11EscapeHatch.Presses)
                {
                    return false;
                }
            }

            hatch.Close();
            return !hatch.IsOpen;
        });

    /// <summary>A method that swallows Escape is got round after three presses, and tried again when the window has the keyboard again.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task SwallowingMethod_IsGotRound()
    {
        var display = await XServerHost.GetDisplayAsync(CancellationToken.None);
        Skip.Unless(display is not null, "This machine has no headless X server.");
        var rules = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        await File.WriteAllTextAsync(rules, SwallowsEscape);
        using var compose = new EnvironmentVariableScope("XCOMPOSEFILE", rules);
        using var modifiers = new EnvironmentVariableScope("XMODIFIERS", "@im=none");
        using var window = new X11Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge(), null, display);
        using var peer = new X11Peer(display!);
        var escapes = 0;
        var typed = 0;
        using var following = window.Events.SubscribeSafe(
            found =>
            {
                escapes += found.Kind == WindowEventKind.KeyDown && found.Code == (uint)Key.Escape ? 1 : 0;
                typed += found.Kind == WindowEventKind.TextInput ? 1 : 0;
            },
            static _ => { });
        window.Show();
        window.Session.InputMethod.SetFocus(true);

        for (var press = 0; press < X11EscapeHatch.Presses; press++)
        {
            peer.SendInput((nint)window.NativeHandle, new(KeyPress, 0, 0, 0, EscapeKey));
        }

        peer.SendInput((nint)window.NativeHandle, new(KeyPress, 0, 0, 0, EscapeKey));
        peer.SendInput((nint)window.NativeHandle, new(KeyRelease, 0, 0, 0, EscapeKey));
        peer.SendInput((nint)window.NativeHandle, new(KeyPress, 0, 0, 0, KeyA));
        var started = Stopwatch.GetTimestamp();
        while (typed == 0 && Stopwatch.GetElapsedTime(started).TotalSeconds < LongestSeconds)
        {
            window.PumpEvents(PumpMilliseconds);
        }

        var through = escapes;
        window.Session.InputMethod.SetFocus(false);
        window.Session.InputMethod.SetFocus(true);
        peer.SendInput((nint)window.NativeHandle, new(KeyPress, 0, 0, 0, EscapeKey));
        window.PumpEvents(PumpMilliseconds);
        window.PumpEvents(PumpMilliseconds);
        File.Delete(rules);

        await Assert.That(through).IsEqualTo(1);
        await Assert.That(typed).IsEqualTo(1);
        await Assert.That(escapes).IsEqualTo(1);
    }
}
