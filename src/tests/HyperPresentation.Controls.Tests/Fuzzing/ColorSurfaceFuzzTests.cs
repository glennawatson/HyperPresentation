// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the kept colour surface against a plain model of when it is made again and when it is filled again.</summary>
public sealed class ColorSurfaceFuzzTests
{
    /// <summary>The side of the frames.</summary>
    private const int Side = 8;

    /// <summary>The most steps in a run.</summary>
    private const int MostSteps = 20;

    /// <summary>The number of sizes, keys and makers a step picks from.</summary>
    private const int Choices = 3;

    /// <summary>The kinds of step.</summary>
    private enum SurfaceAction
    {
        /// <summary>The surface is asked for.</summary>
        Get = 0,

        /// <summary>The surface is marked to be filled again.</summary>
        Reset = 1,

        /// <summary>The surface is let go of.</summary>
        Dispose = 2,
    }

    /// <summary>Gets one step with a size, a key and a maker.</summary>
    private static Gen<SurfaceStep> Steps { get; } = Gen.Select(
        Gen.Enum<SurfaceAction>(),
        Gen.Int[1, Choices],
        Gen.Int[0, Choices - 1],
        Gen.Int[0, 1],
        static (action, size, key, maker) => new SurfaceStep(action, size, (uint)key, maker));

    /// <summary>Verifies the surface is the same one while the size and maker stay, filled when it is new, after a reset, or for a new key, and never otherwise.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRun_FillsExactlyWhenTheModelSays()
    {
        var checkedCases = 0;
        Steps.Array[1, MostSteps].Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var first = new CpuFrame(Side, Side);
                using var second = new CpuFrame(Side, Side);
                IRenderSurfaceFactory[] makers = [first.Backend.Surfaces, second.Backend.Surfaces];
                var surface = new ColorSurface();
                try
                {
                    return Follows(surface, steps, makers);
                }
                finally
                {
                    surface.Dispose();
                }
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies a missing maker or writer, and a size that is not positive, are refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Get_BadArguments_AreRefused()
    {
        var checkedCases = 0;
        Gen.Int[-Choices, 0].Sample(
            size =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var frame = new CpuFrame(Side, Side);
                using var surface = new ColorSurface();
                SurfaceWriter<int> writer = static (RenderTarget _, in int _) => true;
                return Refuses<ArgumentOutOfRangeException>(() => surface.Get(frame.Backend.Surfaces, size, Side, 0, 0, writer))
                    && Refuses<ArgumentOutOfRangeException>(() => surface.Get(frame.Backend.Surfaces, Side, size, 0, 0, writer))
                    && Refuses<ArgumentNullException>(() => surface.Get(null!, Side, Side, 0, 0, writer))
                    && Refuses<ArgumentNullException>(() => surface.Get(frame.Backend.Surfaces, Side, Side, 0, 0, null!));
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Runs the steps on the surface and the model together and checks each request does what the model says.</summary>
    /// <param name="surface">The surface.</param>
    /// <param name="steps">The steps.</param>
    /// <param name="makers">The makers the steps choose between.</param>
    /// <returns><see langword="true"/> when the surface did as the model says.</returns>
    private static bool Follows(ColorSurface surface, SurfaceStep[] steps, IRenderSurfaceFactory[] makers)
    {
        var fills = 0;
        SurfaceWriter<int> writer = (RenderTarget _, in int _) =>
        {
            fills++;
            return true;
        };

        IRenderSurface? held = null;
        var model = new SurfaceModel();
        foreach (var step in steps)
        {
            var before = fills;
            if (step.Action == SurfaceAction.Reset)
            {
                surface.Reset();
                model.Reset();
            }
            else if (step.Action == SurfaceAction.Dispose)
            {
                surface.Dispose();
                model.Dispose();
                held = null;
            }
            else
            {
                var got = surface.Get(makers[step.Maker], step.Size, step.Size, step.Key, 0, writer);
                var expected = model.Get(step);
                var same = ReferenceEquals(got, held);
                held = got;
                if (same == expected.IsNew || fills - before != (expected.Fills ? 1 : 0) || got.Width != step.Size || got.Height != step.Size)
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>Runs a call and says whether it threw the exception that was expected, and no other.</summary>
    /// <typeparam name="TException">The exception expected.</typeparam>
    /// <param name="call">The call.</param>
    /// <returns><see langword="true"/> when it threw that exception.</returns>
    private static bool Refuses<TException>(Func<IRenderSurface> call)
        where TException : Exception
    {
        try
        {
            _ = call();
            return false;
        }
        catch (TException)
        {
            return true;
        }
    }

    /// <summary>The plain model of the kept surface: its size, maker and key, and whether it is filled.</summary>
    private sealed class SurfaceModel
    {
        /// <summary>Whether a surface is held.</summary>
        private bool _held;

        /// <summary>Whether it is filled.</summary>
        private bool _filled;

        /// <summary>The side of the held surface.</summary>
        private int _size;

        /// <summary>The maker of the held surface.</summary>
        private int _maker;

        /// <summary>The key of what is drawn on the held surface.</summary>
        private uint _key;

        /// <summary>Takes a request and says what the surface should do.</summary>
        /// <param name="step">The request.</param>
        /// <returns>What it should do.</returns>
        internal Outcome Get(SurfaceStep step)
        {
            var isNew = !_held || _size != step.Size || _maker != step.Maker;
            if (isNew)
            {
                _filled = false;
            }

            var fills = !_filled || _key != step.Key;
            _held = true;
            _size = step.Size;
            _maker = step.Maker;
            _key = step.Key;
            _filled = true;
            return new(isNew, fills);
        }

        /// <summary>Marks the surface to be filled again.</summary>
        internal void Reset() => _filled = false;

        /// <summary>Lets go of the surface.</summary>
        internal void Dispose()
        {
            _held = false;
            _filled = false;
        }
    }

    /// <summary>One step of a run.</summary>
    /// <param name="Action">What happens.</param>
    /// <param name="Size">The side the surface is asked for at.</param>
    /// <param name="Key">The key of what is drawn on it.</param>
    /// <param name="Maker">Which of the two makers is used.</param>
    private sealed record SurfaceStep(SurfaceAction Action, int Size, uint Key, int Maker);

    /// <summary>What the surface should do for a request.</summary>
    /// <param name="IsNew">Whether a new surface is made.</param>
    /// <param name="Fills">Whether the surface is filled.</param>
    private sealed record Outcome(bool IsNew, bool Fills);
}
