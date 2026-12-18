// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the media session and the stretches it plays on a short silent video, after any run of play, pause and seek commands and at any place.</summary>
/// <remarks>
/// The streams, the player picture and seek content, the glyph and the video playback entry point are covered through these runs and the player tests;
/// the streams hold real decoders and the entry point opens a real window, so neither has a member that takes awkward numbers.
/// </remarks>
public sealed class MediaSessionFuzzTests
{
    /// <summary>The frames in the video.</summary>
    private const int Frames = 4;

    /// <summary>The seconds each frame lasts.</summary>
    private const double FrameSeconds = 0.02;

    /// <summary>The most commands in a run.</summary>
    private const int MostCommands = 6;

    /// <summary>The farthest past the end a seek goes, in seconds.</summary>
    private const double FarSeconds = 5;

    /// <summary>How many runs each property tries; each plays real media, so there are few.</summary>
    private const int Runs = 25;

    /// <summary>The seconds a wait may last.</summary>
    private const double PatienceSeconds = 20;

    /// <summary>The kinds of command.</summary>
    private enum Command
    {
        /// <summary>Play on.</summary>
        Play = 0,

        /// <summary>Stop where the media is.</summary>
        Pause = 1,

        /// <summary>Go to a place and play on.</summary>
        SeekAndPlay = 2,

        /// <summary>Go to a place and show its picture.</summary>
        SeekAndShow = 3,
    }

    /// <summary>Gets one command with a place.</summary>
    private static Gen<MediaCommand> Commands { get; } = Gen.Select(
        Gen.Enum<Command>(),
        Gen.Double[-FarSeconds, FarSeconds],
        static (command, place) => new MediaCommand(command, place));

    /// <summary>Verifies that after any commands the position is finite and not before the start, nothing fails, and the session ends once it is disposed.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Commands_AnyRun_KeepPositionSoundAndEndOnDispose(CancellationToken cancellationToken)
    {
        var checkedCases = 0;
        await Commands.Array[0, MostCommands].SampleAsync(
            async commands =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var rig = new MediaRig(
                    FakeMediaContainer.Build(Frames, FrameSeconds, false, cancellationToken),
                    new FakeMediaPlatform(false, null),
                    Acceleration.Auto,
                    false,
                    TimeProvider.System);
                var streams = rig.HandToSession();
                var session = new MediaSession(() => streams, new(0, true, false), rig.Clock, rig.Controls, rig.Mailbox);
                foreach (var command in commands)
                {
                    Send(session, command);
                }

                var position = session.Position;
                session.Dispose();
                session.Dispose();
                await session.Completion.WaitAsync(TimeSpan.FromSeconds(PatienceSeconds), cancellationToken);
                return double.IsFinite(position) && position >= 0 && !rig.Saw(MediaEvents.Failed);
            },
            iter: Runs,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies a stretch from any place in or out of the video ends cleanly: it tells nothing failed and it reaches the end when it plays on from near the start.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task RunAsync_AnyPlace_EndsCleanly(CancellationToken cancellationToken)
    {
        var checkedCases = 0;
        await Gen.Select(Gen.Double[-FarSeconds, FarSeconds], Gen.Bool, Gen.Bool).SampleAsync(
            async (place, play, preview) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var rig = new MediaRig(
                    FakeMediaContainer.Build(Frames, FrameSeconds, false, cancellationToken),
                    new FakeMediaPlatform(false, null),
                    Acceleration.Auto,
                    false,
                    TimeProvider.System);
                using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                limit.CancelAfter(TimeSpan.FromSeconds(PatienceSeconds));
                var ended = await rig.RunAsync(new(place, play, preview), limit.Token);
                var insideAndPlaying = play && !preview && place >= 0 && place <= FrameSeconds;
                return !rig.Saw(MediaEvents.Failed) && (!insideAndPlaying || ended);
            },
            iter: Runs,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Sends a command to the session.</summary>
    /// <param name="session">The session.</param>
    /// <param name="command">The command.</param>
    private static void Send(MediaSession session, MediaCommand command)
    {
        switch (command.Kind)
        {
            case Command.Play:
            {
                session.Play();
                break;
            }

            case Command.Pause:
            {
                session.Pause();
                break;
            }

            default:
            {
                session.Seek(command.Place, command.Kind == Command.SeekAndPlay);
                break;
            }
        }
    }

    /// <summary>One command of a run.</summary>
    /// <param name="Kind">What the command does.</param>
    /// <param name="Place">The place in seconds, for the commands that go somewhere.</param>
    private sealed record MediaCommand(Command Kind, double Place);
}
