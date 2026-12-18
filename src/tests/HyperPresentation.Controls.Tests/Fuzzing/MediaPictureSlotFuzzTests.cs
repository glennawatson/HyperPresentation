// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperCodecs;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the slot that holds a decoded picture after any run of fills, shows and releases, for pictures of any size and any codec.</summary>
public sealed class MediaPictureSlotFuzzTests
{
    /// <summary>The largest side of a picture.</summary>
    private const int MostSide = 40;

    /// <summary>The most steps in a run.</summary>
    private const int MostSteps = 12;

    /// <summary>The largest time in seconds.</summary>
    private const double MostSeconds = 1000;

    /// <summary>The kinds of step.</summary>
    private enum SlotAction
    {
        /// <summary>A picture is put in.</summary>
        Fill = 0,

        /// <summary>The picture is handed to the presentation.</summary>
        Show = 1,

        /// <summary>The slot lets go of its buffer.</summary>
        Release = 2,
    }

    /// <summary>Gets one step with a picture size, a codec and a time.</summary>
    private static Gen<SlotStep> Steps { get; } = Gen.Select(
        Gen.Enum<SlotAction>(),
        Gen.Int[1, MostSide],
        Gen.Int[1, MostSide],
        Gen.Enum<MediaCodec>(),
        Gen.Double[0, MostSeconds],
        static (action, width, height, codec, time) => new SlotStep(action, width, height, codec, time));

    /// <summary>Verifies after any run the slot holds the size and time of the last picture put in, and no step throws.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRun_KeepsTheLastPicturesSizeAndTime(CancellationToken cancellationToken)
    {
        var checkedCases = 0;
        Steps.Array[1, MostSteps].Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var presentation = new VideoPresentation(static () => { });
                var slot = new MediaPictureSlot();
                var width = 0;
                var height = 0;
                var time = 0.0;
                var filled = false;
                foreach (var step in steps)
                {
                    switch (step.Action)
                    {
                        case SlotAction.Fill:
                        {
                            slot.Fill(new(step.Width, step.Height, step.Time), step.Codec, step.Time, cancellationToken);
                            width = step.Width;
                            height = step.Height;
                            time = step.Time;
                            filled = true;
                            break;
                        }

                        case SlotAction.Show:
                        {
                            if (filled)
                            {
                                slot.Show(presentation);
                                filled = false;
                            }

                            break;
                        }

                        default:
                        {
                            slot.Release();
                            filled = false;
                            break;
                        }
                    }

                    if (slot.Width != width || slot.Height != height || !FuzzNumbers.Near(slot.Time, time))
                    {
                        return false;
                    }
                }

                slot.Release();
                slot.Release();
                return true;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>One step of a run.</summary>
    /// <param name="Action">What happens.</param>
    /// <param name="Width">The width of the picture put in.</param>
    /// <param name="Height">The height of the picture put in.</param>
    /// <param name="Codec">The codec the picture came from.</param>
    /// <param name="Time">The time of the picture in seconds.</param>
    private sealed record SlotStep(SlotAction Action, int Width, int Height, MediaCodec Codec, double Time);
}
