// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a media player with no media open keeps its volume from 0 to 1, names its state in words, and keeps its position from going below 0.</summary>
public sealed class MediaPlayerMemberTests
{
    /// <summary>The most steps in one fuzz case.</summary>
    private const int MostSteps = 16;

    /// <summary>The volume used in the example tests.</summary>
    private const double QuietVolume = 0.25;

    /// <summary>The state word the example sets for playing.</summary>
    private const string Running = "Running";

    /// <summary>What a step does.</summary>
    private enum Target
    {
        /// <summary>Sets the volume.</summary>
        SetVolume = 0,

        /// <summary>Mutes or unmutes the sound.</summary>
        SetMuted = 1,

        /// <summary>Plays or pauses.</summary>
        SetPlaying = 2,
    }

    /// <summary>Verifies that a new player is paused, loud, not buffering, and has no error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_IsPausedLoudAndHasNoError()
    {
        using var player = new MediaPlayer();

        using (Assert.Multiple())
        {
            await Assert.That(player.IsPlaying).IsFalse();
            await Assert.That(player.Volume).IsEqualTo(1.0);
            await Assert.That(player.Muted).IsFalse();
            await Assert.That(player.IsBuffering).IsFalse();
            await Assert.That(player.Error).IsEmpty();
            await Assert.That(player.StateText).IsEqualTo(player.PausedText);
        }
    }

    /// <summary>Verifies that the volume is held from 0 to 1, and one that is not a number is full.</summary>
    /// <param name="asked">The volume asked for.</param>
    /// <param name="expected">The volume kept.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(-QuietVolume, 0.0)]
    [Arguments(QuietVolume, QuietVolume)]
    [Arguments(1.0, 1.0)]
    [Arguments(double.MaxValue, 1.0)]
    [Arguments(double.NegativeInfinity, 0.0)]
    [Arguments(double.NaN, 1.0)]
    public async Task Volume_IsHeldFromZeroToOne(double asked, double expected)
    {
        using var player = new MediaPlayer { Volume = asked };

        await Assert.That(player.Volume).IsEqualTo(expected);
    }

    /// <summary>Verifies that muting keeps the volume.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Muted_KeepsTheVolume()
    {
        using var player = new MediaPlayer { Volume = QuietVolume, Muted = true };

        using (Assert.Multiple())
        {
            await Assert.That(player.Muted).IsTrue();
            await Assert.That(player.Volume).IsEqualTo(QuietVolume);
        }
    }

    /// <summary>Verifies that the state words follow play and pause, and replace the default words.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StateText_FollowsPlayAndPause()
    {
        using var player = new MediaPlayer { PlayingText = Running };

        player.IsPlaying = true;
        var playing = player.StateText;
        player.IsPlaying = false;

        using (Assert.Multiple())
        {
            await Assert.That(playing).IsEqualTo(Running);
            await Assert.That(player.StateText).IsEqualTo(player.PausedText);
        }
    }

    /// <summary>Verifies that a description and state words that are null become empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NullWords_BecomeEmpty()
    {
        using var player = new MediaPlayer { Description = null!, PausedText = null! };

        using (Assert.Multiple())
        {
            await Assert.That(player.Description).IsEmpty();
            await Assert.That(player.PausedText).IsEmpty();
        }
    }

    /// <summary>Verifies that a position below 0 is kept at 0.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Position_BelowZero_IsKeptAtZero()
    {
        using var player = new MediaPlayer { Position = TimeSpan.FromSeconds(-1) };

        await Assert.That(player.Position).IsEqualTo(TimeSpan.Zero);
    }

    /// <summary>Verifies that after any volumes, mutes and plays, the volume is from 0 to 1 and the state word matches playing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySteps_KeepTheVolumeInRangeAndTheStateWordTrue()
    {
        var step = Gen.Select(Gen.Enum<Target>(), PropertyValues.Double, Gen.Bool, static (which, number, flag) => new Step(which, number, flag));
        var cases = 0;
        step.Array[0, MostSteps].Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref cases);
                using var player = new MediaPlayer();
                foreach (var step in steps)
                {
                    Apply(player, step);
                    var word = player.IsPlaying ? player.PlayingText : player.PausedText;
                    if (!(player.Volume >= 0 && player.Volume <= 1) || player.StateText != word)
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that keys and clicks keep the volume from 0 to 1 and the position from going below 0.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsTheVolumeAndPositionInRange() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new MediaPlayer { Volume = QuietVolume },
            static player => player.Volume >= 0 && player.Volume <= 1 && player.Position >= TimeSpan.Zero)).IsTrue();

    /// <summary>Does one step to a player.</summary>
    /// <param name="player">The player.</param>
    /// <param name="step">The step.</param>
    private static void Apply(MediaPlayer player, Step step)
    {
        switch (step.Which)
        {
            case Target.SetVolume:
            {
                player.Volume = step.Number;
                break;
            }

            case Target.SetMuted:
            {
                player.Muted = step.Flag;
                break;
            }

            default:
            {
                player.IsPlaying = step.Flag;
                break;
            }
        }
    }

    /// <summary>One step: what it does, and the number or flag it uses.</summary>
    /// <param name="Which">What it does.</param>
    /// <param name="Number">The volume.</param>
    /// <param name="Flag">Whether to mute or play.</param>
    private sealed record Step(Target Which, double Number, bool Flag);
}
