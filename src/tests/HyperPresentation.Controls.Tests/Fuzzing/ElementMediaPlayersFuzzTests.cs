// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the media player's picture area against any run of keys, presses, volumes, sizes and drawing: it answers only to the keys it names, and volume and position stay in range.</summary>
public sealed class ElementMediaPlayersFuzzTests
{
    /// <summary>The most steps in a run.</summary>
    private const int MostSteps = 16;

    /// <summary>The smallest and largest side the window is resized to.</summary>
    private const int MostSide = 200;

    /// <summary>The grey of the test video's second picture.</summary>
    private const byte Grey = 100;

    /// <summary>The length of the test video.</summary>
    private static readonly TimeSpan Length = TimeSpan.FromSeconds(30);

    /// <summary>The greys of the pictures of the test video.</summary>
    private static readonly byte[] Shades = [0, Grey];

    /// <summary>The keys the player names.</summary>
    private static readonly Key[] Named = [Key.Space, Key.Left, Key.Right, Key.Home, Key.End, Key.Up, Key.Down, Key.M, Key.F];

    /// <summary>The kinds of step in a run.</summary>
    private enum PlayerAction
    {
        /// <summary>A key goes to the player.</summary>
        Key = 0,

        /// <summary>A pointer event goes to the player.</summary>
        Pointer = 1,

        /// <summary>The volume is set.</summary>
        Volume = 2,

        /// <summary>The window is resized and drawn.</summary>
        Draw = 3,

        /// <summary>The player is switched on or off.</summary>
        Toggle = 4,
    }

    /// <summary>Gets one step.</summary>
    private static Gen<PlayerStep> Steps { get; } = Gen.Select(
        Gen.Enum<PlayerAction>(),
        FuzzInputs.Key,
        Gen.Enum<WindowEventKind>().Where(static kind => kind != WindowEventKind.KeyDown),
        Gen.Int[0, MostSide],
        Gen.Int[0, 1 << 3],
        FuzzValues.Double,
        static (action, key, kind, size, buttons, number) => new PlayerStep(action, key, kind, size, (uint)buttons, number));

    /// <summary>Verifies volume and position stay in range, only the named keys and a left press are used, and a switched-off player uses nothing.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRun_KeepsVolumeAndPositionInRangeAndUsesOnlyNamedInput(CancellationToken cancellationToken)
    {
        var file = await MediaFiles.WriteVideoAsync(Shades, Length, cancellationToken);
        await using var harness = new MediaPlayerHarness(new FakeMediaPlatform(false, null));
        harness.Keep(file);
        harness.Player.Source = file.Path;
        await harness.UntilAsync(() => !harness.Player.VideoSize.IsEmpty && harness.Player.Duration > TimeSpan.Zero, cancellationToken);
        var checkedCases = 0;
        await Steps.Array[1, MostSteps].SampleAsync(
            steps =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                foreach (var step in steps)
                {
                    if (!Act(harness, step) || !InRange(harness.Player))
                    {
                        return Task.FromResult(false);
                    }
                }

                return Task.FromResult(true);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies the elements that are not the picture have no value or description from the media player helpers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Describing_AnyOtherElement_GivesNothing()
    {
        var checkedCases = 0;
        FuzzValues.Text.Sample(
            text =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var label = new Label { Text = text! };
                using var canvas = new Canvas();
                return ElementMediaPlayers.ValueOf(label) is null
                    && ElementMediaPlayers.DescriptionOf(label) is null
                    && ElementMediaPlayers.ValueOf(canvas) is null
                    && ElementMediaPlayers.DescriptionOf(canvas) is null;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Does one step and checks its own rule.</summary>
    /// <param name="harness">The harness of the open player.</param>
    /// <param name="step">The step.</param>
    /// <returns><see langword="false"/> when a rule of the step broke.</returns>
    private static bool Act(MediaPlayerHarness harness, PlayerStep step)
    {
        var player = harness.Player;
        switch (step.Action)
        {
            case PlayerAction.Key:
            {
                return KeyRule(player, step.Key);
            }

            case PlayerAction.Pointer:
            {
                return PointerRule(player, step);
            }

            case PlayerAction.Volume:
            {
                player.Volume = step.Number;
                return true;
            }

            case PlayerAction.Draw:
            {
                harness.Driver.Resize(Math.Max(1, step.Size), Math.Max(1, step.Size));
                harness.Driver.Paint();
                return true;
            }

            default:
            {
                player.IsEnabled = !player.IsEnabled;
                return true;
            }
        }
    }

    /// <summary>Sends a key and checks the player took it only if it was on and the key is one it names.</summary>
    /// <param name="player">The player.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the rule held.</returns>
    private static bool KeyRule(MediaPlayer player, Key key)
    {
        var taken = ElementMediaPlayers.Handle(player, new(WindowEventKind.KeyDown, 0, 0, (uint)key, 0));
        return !taken || (player.IsEnabled && Array.IndexOf(Named, key) >= 0);
    }

    /// <summary>Sends a pointer event and checks it is used only if it is a left press while the player is on.</summary>
    /// <param name="player">The player.</param>
    /// <param name="step">The step with the event.</param>
    /// <returns><see langword="true"/> when the rule held.</returns>
    private static bool PointerRule(MediaPlayer player, PlayerStep step)
    {
        var taken = ElementMediaPlayers.Handle(player, new(step.Kind, step.Size, step.Size, step.Buttons, 0));
        var left = step.Kind == WindowEventKind.PointerDown && (step.Buttons & (uint)PointerButtons.Left) != 0;
        return !taken || (player.IsEnabled && left);
    }

    /// <summary>Checks the volume and position are inside their ranges.</summary>
    /// <param name="player">The player.</param>
    /// <returns><see langword="true"/> when they are.</returns>
    private static bool InRange(MediaPlayer player) =>
        player.Volume is >= 0 and <= 1 && player.Position >= TimeSpan.Zero && player.Position <= player.Duration;

    /// <summary>One step of a run.</summary>
    /// <param name="Action">What happens.</param>
    /// <param name="Key">The key, for a key step.</param>
    /// <param name="Kind">The kind of event, for a pointer step.</param>
    /// <param name="Size">A place or side, in pixels.</param>
    /// <param name="Buttons">The buttons of a pointer step.</param>
    /// <param name="Number">A volume.</param>
    private sealed record PlayerStep(PlayerAction Action, Key Key, WindowEventKind Kind, int Size, uint Buttons, double Number);
}
