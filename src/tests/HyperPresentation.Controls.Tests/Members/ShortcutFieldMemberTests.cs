// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a shortcut field records the shortcuts the user presses, signals only changes, and cancels on Escape only when asked to.</summary>
public sealed class ShortcutFieldMemberTests
{
    /// <summary>The most recordings in one fuzz case.</summary>
    private const int MostRecordings = 16;

    /// <summary>The shortcut in the example tests.</summary>
    private static readonly KeyChord Save = new(Key.S, KeyModifiers.Control);

    /// <summary>Another shortcut in the example tests.</summary>
    private static readonly KeyChord SaveAs = new(Key.S, KeyModifiers.Control | KeyModifiers.Shift);

    /// <summary>Verifies that a new field has no shortcut.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_HasNoShortcut()
    {
        using var field = new ShortcutField();

        await Assert.That(field.Shortcut.IsEmpty).IsTrue();
    }

    /// <summary>Verifies that recording a shortcut sets it and signals once, recording it again signals nothing, and clearing signals the empty chord.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Record_SignalsEachChange()
    {
        using var field = new ShortcutField();
        var seen = new List<KeyChord>();
        using var watch = field.ShortcutChanged.SubscribeSafe(seen.Add);

        field.Record(Save);
        field.Record(Save);
        field.Record(default);

        using (Assert.Multiple())
        {
            await Assert.That(seen).IsEquivalentTo([Save, default]);
            await Assert.That(field.Shortcut.IsEmpty).IsTrue();
        }
    }

    /// <summary>Verifies that a shortcut set from code signals nothing, and a disabled field records nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Shortcut_SetFromCodeSignalsNothing_AndADisabledFieldRecordsNothing()
    {
        using var field = new ShortcutField();
        var signals = 0;
        using var watch = field.ShortcutChanged.SubscribeSafe(_ => signals++);

        field.Shortcut = Save;
        field.IsEnabled = false;
        field.Record(SaveAs);

        using (Assert.Multiple())
        {
            await Assert.That(signals).IsEqualTo(0);
            await Assert.That(field.Shortcut).IsEqualTo(Save);
        }
    }

    /// <summary>Verifies that Escape cancels only when the field is asked to, and the cancel is signalled.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Cancel_OnlyTakesEscapeWhenAskedTo()
    {
        using var field = new ShortcutField();
        var cancels = 0;
        using var watch = field.Cancelled.SubscribeSafe(_ => cancels++);

        var plain = field.Cancel();
        field.CancelsOnEscape = true;
        var asked = field.Cancel();

        using (Assert.Multiple())
        {
            await Assert.That(plain).IsFalse();
            await Assert.That(asked).IsTrue();
            await Assert.That(cancels).IsEqualTo(1);
        }
    }

    /// <summary>Verifies that after any run of recordings the field holds the last one it took, and signalled each change.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRecordings_LeaveTheLastShortcutAndSignalEachChange()
    {
        var chord = Gen.Select(FuzzInputs.Key, FuzzInputs.Modifiers, static (key, modifiers) => new KeyChord(key, modifiers));
        var cases = 0;
        chord.Array[0, MostRecordings].Sample(
            chords =>
            {
                _ = Interlocked.Increment(ref cases);
                using var field = new ShortcutField();
                var signals = 0;
                using var watch = field.ShortcutChanged.SubscribeSafe(_ => signals++);
                var expected = default(KeyChord);
                var expectedSignals = 0;
                foreach (var next in chords)
                {
                    field.Record(next);
                    expectedSignals += next == expected ? 0 : 1;
                    expected = next;
                }

                return field.Shortcut == expected && signals == expectedSignals;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that after any keys and clicks the field's shortcut is the last one it signalled, or none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_LeavesTheLastShortcutItSignalled()
    {
        var last = default(KeyChord);
        var kept = ElementInWindow.KeepsRule(
            () =>
            {
                last = default;
                var field = new ShortcutField();
                _ = field.ShortcutChanged.SubscribeSafe(chord => last = chord);
                return field;
            },
            field => field.Shortcut == last);

        await Assert.That(kept).IsTrue();
    }
}
