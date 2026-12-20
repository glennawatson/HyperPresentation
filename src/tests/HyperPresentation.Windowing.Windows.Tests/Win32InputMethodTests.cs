// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks what the Windows input method publishes and types for each of its messages, with the composition strings supplied by the test.</summary>
public sealed class Win32InputMethodTests
{
    /// <summary>The text being built.</summary>
    private const string Building = "ni";

    /// <summary>The text committed.</summary>
    private const string Committed = "你";

    /// <summary>The longest run of messages.</summary>
    private const int LongestRun = 12;

    /// <summary>The messages a fuzz run picks from.</summary>
    private static readonly uint[] Messages =
    [
        Win32InputMethod.StartComposition,
        Win32InputMethod.Composition,
        Win32InputMethod.EndComposition,
        Win32InputMethod.SetContext,
        0,
    ];

    /// <summary>Verifies the composition is published, committed text is typed and the end is said once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Composition_PublishesPreeditThenTypesTheResult()
    {
        using var run = new Run();

        _ = run.Method.TryHandle(0, Win32InputMethod.StartComposition, 0, out _);
        _ = run.Method.TryHandle(0, Win32InputMethod.Composition, (nint)Win32InputMethod.CompositionString, out _);
        _ = run.Method.TryHandle(0, Win32InputMethod.Composition, (nint)Win32InputMethod.ResultString, out _);
        _ = run.Method.TryHandle(0, Win32InputMethod.EndComposition, 0, out _);

        await Assert.That(run.Compositions.Select(static c => c.Text)).IsEquivalentTo([Building, string.Empty]);
        await Assert.That(run.Typed.Select(static typed => typed.Character.ToString())).IsEquivalentTo([Committed]);
    }

    /// <summary>Verifies the start and composition messages are consumed, and the system's composition window is turned off.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Messages_AreConsumedAndTheSystemWindowIsTurnedOff()
    {
        using var run = new Run();

        var started = run.Method.TryHandle(0, Win32InputMethod.StartComposition, 0, out _);
        var composed = run.Method.TryHandle(0, Win32InputMethod.Composition, 0, out _);
        var context = run.Method.TryHandle(0, Win32InputMethod.SetContext, -1, out var forward);
        var other = run.Method.TryHandle(0, 0, 0, out _);

        await Assert.That(started && composed).IsTrue();
        await Assert.That(context || other).IsFalse();
        await Assert.That((long)forward & 0x80000000L).IsEqualTo(0);
    }

    /// <summary>Verifies any order of messages ends with the composition not showing after an end message.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRunOfMessages_NeverLeavesACompositionAfterTheEnd()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, Messages.Length - 1], Gen.Int).Array[0, LongestRun].Sample(
            steps =>
            {
                checkedCases++;
                using var run = new Run();
                foreach (var (index, flags) in steps)
                {
                    _ = run.Method.TryHandle(0, Messages[index], flags, out _);
                }

                _ = run.Method.TryHandle(0, Win32InputMethod.EndComposition, 0, out _);
                return run.Compositions.Count == 0 || run.Compositions[^1].Text.Length == 0;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>An input method with stand-in composition strings, and what it published.</summary>
    private sealed class Run : IDisposable
    {
        /// <summary>What was typed.</summary>
        private readonly Signal<TypedCharacter> _characters = new();

        /// <summary>What was chosen to type over.</summary>
        private readonly Signal<SurroundingSelection> _selections = new();

        /// <summary>The subscription to what is typed.</summary>
        private readonly IDisposable _typed;

        /// <summary>The composition subscription.</summary>
        private readonly IDisposable _composed;

        /// <summary>Initializes a new instance of the <see cref="Run"/> class.</summary>
        internal Run()
        {
            _typed = _characters.SubscribeSafe(Typed.Add);
            Method = new(
                _characters,
                _selections,
                static (_, index) => index == Win32InputMethod.ResultString ? Committed : Building,
                static _ => Building.Length);
            _composed = Method.Compositions.SubscribeSafe(Compositions.Add);
        }

        /// <summary>Gets the input method.</summary>
        internal Win32InputMethod Method { get; }

        /// <summary>Gets the compositions published.</summary>
        internal List<TextComposition> Compositions { get; } = [];

        /// <summary>Gets the characters typed.</summary>
        internal List<TypedCharacter> Typed { get; } = [];

        /// <inheritdoc/>
        public void Dispose()
        {
            _composed.Dispose();
            _typed.Dispose();
            Method.Dispose();
            _characters.Dispose();
            _selections.Dispose();
        }
    }
}
