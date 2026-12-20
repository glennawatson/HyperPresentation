// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Linux;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks what becomes of a held button and a drag when a window is rebuilt, over stand-ins for the pointer calls.</summary>
public sealed class X11PressTests
{
    /// <summary>The state bit of the left button.</summary>
    private const uint LeftState = 1U << 8;

    /// <summary>Where the pointer is pressed across.</summary>
    private const int PressX = 10;

    /// <summary>Where the pointer is pressed down.</summary>
    private const int PressY = 20;

    /// <summary>Where the pointer is found afterwards, across the window.</summary>
    private const int FoundX = 30;

    /// <summary>Where it is found down the window.</summary>
    private const int FoundY = 40;

    /// <summary>Where it is found across the screen.</summary>
    private const int RootX = 130;

    /// <summary>Where it is found down the screen.</summary>
    private const int RootY = 140;

    /// <summary>The most steps a property takes.</summary>
    private const int MostSteps = 12;

    /// <summary>The kinds of step a property takes.</summary>
    private const int Kinds = 6;

    /// <summary>A button still held keeps the pointer on the new window, reports where it is, and lets go when released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HeldButton_IsTakenUpAgain()
    {
        using var run = new Run(LeftState);
        run.Press.Press(Pointer(PressX, PressY, PointerButtons.Left));
        run.Press.Lose(null);
        var lost = run.Press.IsLost;

        run.Press.Resume(run.Calls, run.Moved, run.Cancelled);
        run.Press.Resume(run.Calls, run.Moved, run.Cancelled);
        run.Press.Release(Pointer(FoundX, FoundY, PointerButtons.Left), run.Calls);

        await Assert.That(lost).IsTrue();
        await Assert.That(run.Seen.Single()).IsEqualTo(new(nameof(IPlatformWindow.PointerMoved), Pointer(FoundX, FoundY, PointerButtons.Left)));
        await Assert.That(run.Grabs).IsEqualTo(1);
        await Assert.That(run.Ungrabs).IsEqualTo(1);
    }

    /// <summary>A button let go while the window was gone, or a pointer the server will not give, cancels the press.</summary>
    /// <param name="held">The state bits the server reports.</param>
    /// <param name="grants">Whether the server gives the pointer.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0U, true)]
    [Arguments(LeftState, false)]
    public async Task PressThatCannotBeKept_IsCancelled(uint held, bool grants)
    {
        using var run = new Run(held) { Grants = grants };
        run.Press.Press(Pointer(PressX, PressY, PointerButtons.Left));
        run.Press.Lose(null);

        run.Press.Resume(run.Calls, run.Moved, run.Cancelled);

        await Assert.That(run.Seen.Single()).IsEqualTo(new(nameof(IPlatformWindow.PointerCancelled), Pointer(PressX, PressY, PointerButtons.Left)));
        await Assert.That(run.Press.IsLost).IsFalse();
        await Assert.That(run.Ungrabs).IsEqualTo(0);
    }

    /// <summary>A drag to other windows starts again while its button is held, and the control that began it lets go.</summary>
    /// <param name="held">The state bits the server reports.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(LeftState)]
    [Arguments(0U)]
    public async Task Drag_IsStartedAgainWhileHeld(uint held)
    {
        using var run = new Run(held);
        run.Press.Press(Pointer(PressX, PressY, PointerButtons.Left));
        var payload = SelectionPayload.Files(["/tmp/dragged"]);
        run.Press.Lose(payload);
        run.Press.Lose(null);

        run.Press.Resume(run.Calls, run.Moved, run.Cancelled);

        await Assert.That(run.Seen.Single().Name).IsEqualTo(nameof(IPlatformWindow.PointerCancelled));
        await Assert.That(run.Dragged.Count).IsEqualTo(held == 0 ? 0 : 1);
        await Assert.That(run.Dragged.TrueForAll(drag => drag == new Started(payload, RootX, RootY))).IsTrue();
        await Assert.That(run.Grabs).IsEqualTo(0);
    }

    /// <summary>A pointer taken up again is let go of only when the last of the buttons is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TakenPointer_IsKeptUntilEveryButtonIsUp()
    {
        using var run = new Run(LeftState);
        run.Press.Press(Pointer(PressX, PressY, PointerButtons.Left));
        run.Press.Lose(null);
        run.Press.Resume(run.Calls, run.Moved, run.Cancelled);
        run.Press.Press(Pointer(PressX, PressY, PointerButtons.Right));
        run.Press.Release(Pointer(PressX, PressY, PointerButtons.Left), run.Calls);
        var whileHeld = run.Ungrabs;
        run.Press.Release(Pointer(PressX, PressY, PointerButtons.Right), run.Calls);

        await Assert.That(whileHeld).IsEqualTo(0);
        await Assert.That(run.Ungrabs).IsEqualTo(1);
    }

    /// <summary>A pointer the server cannot report holds nothing, whatever it left in the other answers.</summary>
    [Test]
    [Category("Fuzz")]
    public void UnreportedPointer_HoldsNothing() =>
        Gen.Select(Gen.Int, Gen.Int, Gen.UInt).Sample(
            static (shown, place, mask) =>
            {
                var reported = new X11PointerState(place, place, place, place, mask);
                return X11PointerState.Of(shown, reported) == (shown == 0 ? default : reported) && X11PointerState.Of(0, reported) == default;
            },
            iter: FuzzCounts.Iterations);

    /// <summary>A rebuild with nothing held, and a press released before it, leave nothing to do.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NothingHeld_DoesNothing()
    {
        using var run = new Run(LeftState);
        run.Press.Press(Pointer(PressX, PressY, PointerButtons.Left));
        run.Press.Move(Pointer(FoundX, FoundY, PointerButtons.None));
        run.Press.Release(Pointer(FoundX, FoundY, PointerButtons.Left), run.Calls);
        run.Press.Lose(null);

        run.Press.Resume(run.Calls, run.Moved, run.Cancelled);
        run.Press.Cancel(run.Cancelled);

        await Assert.That(run.Seen).IsEmpty();
        await Assert.That(run.Press.IsLost).IsFalse();
    }

    /// <summary>
    /// Whatever order presses, releases, rebuilds and resumes come in, the pointer is never let go more often than it was taken, and
    /// a cancel is only told for buttons the app knew were held.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyOrder_KeepsGrabsPaired()
    {
        var checkedCases = 0;

        Gen.Select(Gen.Int[0, Kinds - 1], Gen.Int[0, (int)LeftState], Gen.Bool).Array[0, MostSteps]
            .Sample(
                steps =>
                {
                    checkedCases++;
                    using var run = new Run(LeftState);
                    foreach (var (kind, state, grants) in steps)
                    {
                        run.Held = (uint)state;
                        run.Grants = grants;
                        Step(run, kind);
                    }

                    return run.Ungrabs <= run.Grabs && run.Seen.TrueForAll(static e => e.Name != nameof(IPlatformWindow.PointerCancelled) || e.As<PointerInput>().Buttons != PointerButtons.None);
                },
                iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Does one step, chosen by number.</summary>
    /// <param name="run">The press and its stand-ins.</param>
    /// <param name="kind">The kind.</param>
    private static void Step(Run run, int kind)
    {
        Action[] steps =
        [
            () => run.Press.Press(Pointer(PressX, PressY, PointerButtons.Left)),
            () => run.Press.Release(Pointer(PressX, PressY, PointerButtons.Left), run.Calls),
            () => run.Press.Lose(null),
            () => run.Press.Lose(SelectionPayload.Files(["/tmp/dragged"])),
            () => run.Press.Resume(run.Calls, run.Moved, run.Cancelled),
            () => run.Press.Cancel(run.Cancelled),
        ];
        steps[kind]();
    }

    /// <summary>Makes pointer input with no keys held.</summary>
    /// <param name="x">Where, across the window.</param>
    /// <param name="y">Where, down the window.</param>
    /// <param name="buttons">The buttons.</param>
    /// <returns>The input.</returns>
    private static PointerInput Pointer(int x, int y, PointerButtons buttons) => new(x, y, buttons, KeyModifiers.None);

    /// <summary>A press with stand-ins for the pointer calls.</summary>
    private sealed class Run : IDisposable
    {
        /// <summary>The watch on the moves.</summary>
        private readonly IDisposable _watchMoves;

        /// <summary>The watch on the cancelled presses.</summary>
        private readonly IDisposable _watchCancels;

        /// <summary>Initializes a new instance of the <see cref="Run"/> class.</summary>
        /// <param name="held">The state bits the server reports.</param>
        internal Run(uint held)
        {
            Held = held;
            _watchMoves = Moved.SubscribeSafe(pointer => Seen.Add(new(nameof(IPlatformWindow.PointerMoved), pointer)));
            _watchCancels = Cancelled.SubscribeSafe(pointer => Seen.Add(new(nameof(IPlatformWindow.PointerCancelled), pointer)));
            Calls = new(
                () => new(RootX, RootY, FoundX, FoundY, Held),
                () =>
                {
                    Grabs += Grants ? 1 : 0;
                    return Grants;
                },
                () => Ungrabs++,
                (payload, x, y) => Dragged.Add(new(payload, x, y)));
        }

        /// <summary>Gets or sets the state bits the server reports.</summary>
        internal uint Held { get; set; }

        /// <summary>Gets or sets a value indicating whether the server gives the pointer.</summary>
        internal bool Grants { get; set; } = true;

        /// <summary>Gets how often the pointer was taken.</summary>
        internal int Grabs { get; private set; }

        /// <summary>Gets how often it was let go.</summary>
        internal int Ungrabs { get; private set; }

        /// <summary>Gets the press.</summary>
        internal X11Press Press { get; } = new();

        /// <summary>Gets the calls.</summary>
        internal X11PressCalls Calls { get; }

        /// <summary>Gets what takes the moves.</summary>
        internal Signal<PointerInput> Moved { get; } = new();

        /// <summary>Gets what takes the cancelled presses.</summary>
        internal Signal<PointerInput> Cancelled { get; } = new();

        /// <summary>Gets what was reported.</summary>
        internal List<WindowReport> Seen { get; } = [];

        /// <summary>Gets the drags started.</summary>
        internal List<Started> Dragged { get; } = [];

        /// <summary>Releases the signals.</summary>
        public void Dispose()
        {
            _watchMoves.Dispose();
            _watchCancels.Dispose();
            Moved.Dispose();
            Cancelled.Dispose();
        }
    }

    /// <summary>A drag that was started.</summary>
    /// <param name="Payload">Its data.</param>
    /// <param name="X">Where, across the screen.</param>
    /// <param name="Y">Where, down the screen.</param>
    private sealed record Started(SelectionPayload Payload, int X, int Y);
}
