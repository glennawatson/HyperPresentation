// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.KeyBindings;
using static HyperPresentation.Controls.Tests.KeyBindings.KeyBindingTestKit;

namespace HyperPresentation.Controls.Tests.KeyBindings;

/// <summary>Checks many threads can read the table while others change it, with no lock, and every result is one a real state gives.</summary>
public sealed class KeyBindingConcurrencyTests
{
    /// <summary>How many changes the writer makes.</summary>
    private const int WriterTurns = 3000;

    /// <summary>How many lookups each reader makes.</summary>
    private const int ReaderTurns = 200_000;

    /// <summary>How often the writer resets everything instead of one action.</summary>
    private const int ResetEvery = 7;

    /// <summary>The ids the writers change.</summary>
    private static readonly string[] Ids = ["controls.up", "controls.down", "controls.left"];

    /// <summary>The chords the writers use.</summary>
    private static readonly KeyChord[] Chosen = [Chord("Ctrl+H"), Chord("Ctrl+J"), Chord("Ctrl+K"), Chord("Ctrl+L")];

    /// <summary>The chords a rebound command gives the controls.</summary>
    private static readonly KeyChord[] Commands = [Chord("Up"), Chord("Down"), Chord("Left")];

    /// <summary>Verifies writers on several threads leave the table in a state some order of them gives.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Writers_AreLinearizable()
    {
        var setting = Gen.Select(Gen.Int[0, Ids.Length - 1], Gen.Int[0, Chosen.Length - 1], static (id, chord) => new Setting(id, chord));
        Gen.Const(static () => new RegistryProbe()).SampleParallel(
            setting.Operation<RegistryProbe>(static s => $"Set({Ids[s.Id]}, {Chosen[s.Chord]})", static (probe, s) => probe.Registry.Set(Ids[s.Id], [Chosen[s.Chord]])),
            Gen.Int[0, Ids.Length - 1].Operation<RegistryProbe>(static i => $"Reset({Ids[i]})", static (probe, i) => probe.Registry.Reset(Ids[i])),
            Gen.Operation<RegistryProbe>("ResetAll()", static probe => probe.Registry.ResetAll()));

        using RegistryProbe first = new();
        using RegistryProbe second = new();

        await Assert.That(first.Equals(second)).IsTrue();
    }

    /// <summary>Verifies readers on many threads only ever see a chord a snapshot gives, while a writer swaps snapshots under them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Readers_NeverSeeATornSnapshot_WhileWritersSwap()
    {
        var registry = new KeyBindingRegistry();
        var torn = 0;
        var readsDone = 0L;

        Parallel.Invoke(
            () =>
            {
                for (var i = 0; i < WriterTurns; i++)
                {
                    _ = registry.Set(Ids[i % Ids.Length], [Chosen[i % Chosen.Length]]);
                    _ = i % ResetEvery == 0 ? registry.ResetAll() : registry.Reset(Ids[i % Ids.Length]);
                }
            },
            () => Parallel.For(
                0,
                Environment.ProcessorCount,
                _ =>
                {
                    var last = -1;
                    for (var i = 0; i < ReaderTurns; i++)
                    {
                        var snapshot = registry.Snapshot;
                        var pressed = Chosen[i % Chosen.Length];
                        if (!IsReachable(pressed, snapshot.Translate(pressed)) || snapshot.Version < last)
                        {
                            _ = Interlocked.Increment(ref torn);
                        }

                        last = snapshot.Version;
                        _ = Interlocked.Increment(ref readsDone);
                    }
                }));

        await Assert.That(torn).IsEqualTo(0);
        await Assert.That(readsDone).IsEqualTo((long)Environment.ProcessorCount * ReaderTurns);
        await Assert.That(registry.Snapshot.Version).IsGreaterThan(0);
    }

    /// <summary>Gets whether a translation is one the chosen chords can give: itself, nothing, or the key of a command the writers change.</summary>
    /// <param name="pressed">The chord pressed.</param>
    /// <param name="result">What it was turned into.</param>
    /// <returns><see langword="true"/> when a real state could give the result.</returns>
    private static bool IsReachable(KeyChord pressed, KeyChord result) => result == pressed || result.IsEmpty || Array.IndexOf(Commands, result) >= 0;

    /// <summary>One change a writer makes.</summary>
    /// <param name="Id">The index of the action to change.</param>
    /// <param name="Chord">The index of the chord to give it.</param>
    private readonly record struct Setting(int Id, int Chord);
}
