// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Text;
using HyperPresentation.Platform.Linux.Wayland;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Types at a real input method through a real compositor: KWin with IBus's Wayland bridge, in a headless session.</summary>
public sealed class WaylandInputMethodSmokeTests
{
    /// <summary>Set by the headless runner when it started the compositor with an input method.</summary>
    private const string InputMethodVariable = "HYPERPRESENTATION_INPUT_METHOD";

    /// <summary>IBus's simple engine, which types a code point by its number.</summary>
    private const string Engine = "xkb:us::eng";

    /// <summary>The longest one step waits.</summary>
    private const int StepSeconds = 30;

    /// <summary>One wait for events.</summary>
    private const int PumpMilliseconds = 20;

    /// <summary>The left Control key's evdev code.</summary>
    private const uint Control = 29;

    /// <summary>The left Shift key's evdev code.</summary>
    private const uint Shift = 42;

    /// <summary>The U key.</summary>
    private const uint KeyU = 22;

    /// <summary>The digit 6 key.</summary>
    private const uint KeySix = 7;

    /// <summary>The digit 1 key.</summary>
    private const uint KeyOne = 2;

    /// <summary>The Enter key.</summary>
    private const uint Enter = 28;

    /// <summary>A code point typed by its number shows as preedit while it is typed, and is committed as text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnicodeEntry_ShowsPreeditThenCommits()
    {
        Skip.Unless(
            Environment.GetEnvironmentVariable(InputMethodVariable) is { Length: > 0 },
            "Run through src/tools/RunHeadlessTests.cs on a machine with KWin and IBus, which starts the compositor with the input method.");
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(StepSeconds + StepSeconds));
        using var keyboard = FakeInputKeyboard.TryOpen(limit.Token);
        Skip.Unless(keyboard is not null, "The compositor offers no fake input to type with.");
        await ChooseEngineAsync(limit.Token);
        using var window = new WaylandWindow(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge(), "hyperpresentation-tests");
        var typed = new StringBuilder();
        var preedits = new List<string>();
        var seen = new List<string>();
        using var keys = window.KeyDown.SubscribeSafe(found => seen.Add($"{found}"), static _ => { });
        using var typing = window.TextInput.SubscribeSafe(
            found =>
            {
                seen.Add($"{found}");
                _ = typed.Append(found.Character);
            },
            static _ => { });
        using var compositions = window.Compositions.SubscribeSafe(found => preedits.Add(found.Text), static _ => { });
        window.Show();
        using (var pass = window.Backend.BeginFrame())
        {
            pass.Clear(0xFF000000);
        }

        window.StartTextInput(new(new(1, 1, 1, 1), TextContentPurpose.Normal, TextContentHints.None));
        await Assert.That(PumpUntil(window, () => window.IsActive)).IsTrue();

        // The input method takes a moment to take the focus, so the entry is tried until it answers.
        var composed = false;
        for (var started = Stopwatch.GetTimestamp(); !composed && Stopwatch.GetElapsedTime(started).TotalSeconds < StepSeconds;)
        {
            keyboard!.Key(Control, true);
            keyboard.Key(Shift, true);
            keyboard.Key(KeyU, true);
            keyboard.Key(KeyU, false);
            keyboard.Key(Shift, false);
            keyboard.Key(Control, false);
            composed = PumpFor(window, () => preedits.Count > 0, 1);
        }

        await Assert.That(composed ? string.Empty : $"no preedit; events: {string.Join(' ', seen)}").IsEqualTo(string.Empty);
        foreach (var code in new[] { KeySix, KeyOne })
        {
            keyboard!.Key(code, true);
            keyboard.Key(code, false);
        }

        await Assert.That(PumpUntil(window, () => preedits.Exists(static text => text.Contains("61", StringComparison.Ordinal)))).IsTrue();
        keyboard!.Key(Enter, true);
        keyboard.Key(Enter, false);

        await Assert.That(PumpUntil(window, () => typed.ToString().Contains('a', StringComparison.Ordinal))).IsTrue();
        await Assert.That(preedits[^1]).IsEqualTo(string.Empty);
    }

    /// <summary>Makes the private IBus daemon use its simple engine, asking until the daemon has started.</summary>
    /// <param name="cancellationToken">Bounds the wait.</param>
    /// <returns>A task representing the wait.</returns>
    private static async Task ChooseEngineAsync(CancellationToken cancellationToken)
    {
        using var pace = new PeriodicTimer(TimeSpan.FromSeconds(1));
        var chosen = false;
        while (!chosen)
        {
            _ = await IbusAsync(["engine", Engine], cancellationToken);
            chosen = (await IbusAsync(["engine"], cancellationToken)).Trim() == Engine;
            if (!chosen)
            {
                _ = await pace.WaitForNextTickAsync(cancellationToken);
            }
        }
    }

    /// <summary>Runs the IBus command against the private daemon.</summary>
    /// <param name="arguments">The command's arguments.</param>
    /// <param name="cancellationToken">Bounds the wait.</param>
    /// <returns>What it printed.</returns>
    private static async Task<string> IbusAsync(string[] arguments, CancellationToken cancellationToken)
    {
        using var process = Process.Start(new ProcessStartInfo("ibus", arguments) { RedirectStandardOutput = true })!;
        var printed = await process.StandardOutput.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        return printed;
    }

    /// <summary>Pumps the window until something is so.</summary>
    /// <param name="window">The window.</param>
    /// <param name="done">What is waited for.</param>
    /// <returns><see langword="true"/> when it came.</returns>
    private static bool PumpUntil(WaylandWindow window, Func<bool> done) => PumpFor(window, done, StepSeconds);

    /// <summary>Pumps the window until something is so, or a time passes.</summary>
    /// <param name="window">The window.</param>
    /// <param name="done">What is waited for.</param>
    /// <param name="seconds">The longest to wait.</param>
    /// <returns><see langword="true"/> when it came.</returns>
    private static bool PumpFor(WaylandWindow window, Func<bool> done, int seconds)
    {
        var started = Stopwatch.GetTimestamp();
        while (!done() && Stopwatch.GetElapsedTime(started).TotalSeconds < seconds)
        {
            window.PumpEvents(PumpMilliseconds);
        }

        return done();
    }
}
