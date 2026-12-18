// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the mailbox a media worker reports to: what it tells the owner, and when, against a plain model.</summary>
public sealed class MediaMailboxFuzzTests
{
    /// <summary>The most steps in one case.</summary>
    private const int MostSteps = 30;

    /// <summary>The largest place, in seconds.</summary>
    private const double Reach = 100;

    /// <summary>A move of a tenth of a second, which is the step the place is told in.</summary>
    private const double Tenth = 0.1;

    /// <summary>A move of a twentieth of a second, which is too small to tell.</summary>
    private const double Twentieth = 0.05;

    /// <summary>The kinds of step.</summary>
    private enum MailAction
    {
        /// <summary>The media opened.</summary>
        Opened = 0,

        /// <summary>The place moved.</summary>
        Moved = 1,

        /// <summary>The worker started or stopped waiting.</summary>
        Waiting = 2,

        /// <summary>The media ended.</summary>
        Ended = 3,

        /// <summary>The media failed.</summary>
        Failed = 4,

        /// <summary>The picture changed size.</summary>
        Resized = 5,

        /// <summary>The owner stopped listening.</summary>
        Detach = 6,
    }

    /// <summary>Gets one step, with a place in seconds, a flag and a message it may use.</summary>
    private static Gen<MailStep> Steps { get; } = Gen.Select(
        Gen.Enum<MailAction>(),
        Gen.Frequency((FuzzCounts.Common, Gen.Double[-Reach, Reach]), (FuzzCounts.Rare, Gen.OneOf(0D, Tenth, -Tenth, Twentieth, 1D))),
        Gen.Bool,
        ChartInputs.Names,
        static (action, seconds, flag, text) => new MailStep(action, seconds, flag, text));

    /// <summary>Verifies that with no context each event is told at once, a place only after a tenth of a second's move, and nothing after the owner detaches.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Steps_WithNoContext_AreToldAtOnceAsTheModelSays()
    {
        var checkedCases = 0;
        Steps.Array[1, MostSteps].Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var told = new List<MediaEvents>();
                var mailbox = new MediaMailbox(null, told.Add);
                var model = new MailModel();
                foreach (var step in steps)
                {
                    var expected = model.Apply(step);
                    var before = told.Count;
                    Do(mailbox, step);
                    if (told.Count - before != (expected == MediaEvents.None ? 0 : 1) || (expected != MediaEvents.None && told[^1] != expected) || !model.Matches(mailbox))
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that with a context everything raised before the context runs is told once, as the union of what was raised, and nothing is told when the owner detached first.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Steps_WithAContext_AreToldOnceTogether()
    {
        var checkedCases = 0;
        Gen.Select(Steps.Array[1, MostSteps], Gen.Bool).Sample(
            (steps, detachFirst) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var context = new QueuedContext();
                var told = new List<MediaEvents>();
                var mailbox = new MediaMailbox(context, told.Add);
                var model = new MailModel();
                var union = MediaEvents.None;
                foreach (var step in steps.Where(static step => step.Action != MailAction.Detach))
                {
                    union |= model.Apply(step);
                    Do(mailbox, step);
                }

                var posted = context.Pending;
                if (detachFirst)
                {
                    mailbox.Detach();
                }

                context.RunAll();
                MediaEvents[] expected = detachFirst || union == MediaEvents.None ? [] : [union];
                return posted == (union == MediaEvents.None ? 0 : 1) && told.SequenceEqual(expected) && model.Matches(mailbox);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Does one step to a mailbox.</summary>
    /// <param name="mailbox">The mailbox.</param>
    /// <param name="step">The step.</param>
    private static void Do(MediaMailbox mailbox, MailStep step)
    {
        switch (step.Action)
        {
            case MailAction.Opened:
            {
                mailbox.Opened(new(TimeSpan.FromSeconds(step.Seconds), Acceleration.Cpu, step.Text, step.Flag, step.Flag));
                break;
            }

            case MailAction.Moved:
            {
                mailbox.Moved(step.Seconds);
                break;
            }

            case MailAction.Waiting:
            {
                mailbox.Waiting(step.Flag);
                break;
            }

            case MailAction.Ended:
            {
                mailbox.Ended();
                break;
            }

            case MailAction.Failed:
            {
                mailbox.Failed(step.Text);
                break;
            }

            case MailAction.Resized:
            {
                mailbox.Resized();
                break;
            }

            default:
            {
                mailbox.Detach();
                break;
            }
        }
    }

    /// <summary>The plain model of the mailbox: what it holds and what each step tells.</summary>
    private sealed class MailModel
    {
        /// <summary>The ticks a place must move from the last one told before it is told again.</summary>
        private const long PositionStep = TimeSpan.TicksPerSecond / 10;

        /// <summary>The place last held, in ticks.</summary>
        private long _position;

        /// <summary>The place last told, in ticks.</summary>
        private long _told;

        /// <summary>Whether the worker waits.</summary>
        private bool _waiting;

        /// <summary>The reason the media failed.</summary>
        private string _error = string.Empty;

        /// <summary>Whether the owner stopped listening.</summary>
        private bool _detached;

        /// <summary>Whether any media opened.</summary>
        private bool _opened;

        /// <summary>Does a step to the model.</summary>
        /// <param name="step">The step.</param>
        /// <returns>What the mailbox should tell for the step.</returns>
        internal MediaEvents Apply(MailStep step)
        {
            var raised = Raised(step);
            if (step.Action == MailAction.Detach)
            {
                _detached = true;
            }

            return _detached && step.Action != MailAction.Detach ? MediaEvents.None : raised;
        }

        /// <summary>Checks what the mailbox holds against the model.</summary>
        /// <param name="mailbox">The mailbox.</param>
        /// <returns><see langword="true"/> when they agree.</returns>
        internal bool Matches(MediaMailbox mailbox) =>
            mailbox.Position.Ticks == _position && mailbox.IsBuffering == _waiting && mailbox.Error == _error && (mailbox.Info is not null) == _opened;

        /// <summary>Takes what a step changes and says what it raises, before the owner's attention is considered.</summary>
        /// <param name="step">The step.</param>
        /// <returns>The event, or none.</returns>
        private MediaEvents Raised(MailStep step)
        {
            switch (step.Action)
            {
                case MailAction.Opened:
                {
                    _opened = true;
                    return MediaEvents.Opened;
                }

                case MailAction.Moved:
                {
                    return Move(step.Seconds);
                }

                case MailAction.Waiting:
                {
                    var changed = _waiting != step.Flag;
                    _waiting = step.Flag;
                    return changed ? MediaEvents.Buffering : MediaEvents.None;
                }

                case MailAction.Ended:
                {
                    return MediaEvents.Ended;
                }

                case MailAction.Failed:
                {
                    _error = step.Text;
                    return MediaEvents.Failed;
                }

                case MailAction.Resized:
                {
                    return MediaEvents.Resized;
                }

                default:
                {
                    return MediaEvents.None;
                }
            }
        }

        /// <summary>Moves the held place, and says whether the move is far enough from the last told place to tell.</summary>
        /// <param name="seconds">The place in seconds.</param>
        /// <returns>The position event, or none.</returns>
        private MediaEvents Move(double seconds)
        {
            _position = (long)(seconds * TimeSpan.TicksPerSecond);
            if (Math.Abs(_position - _told) < PositionStep)
            {
                return MediaEvents.None;
            }

            _told = _position;
            return MediaEvents.Position;
        }
    }

    /// <summary>A context that keeps what is posted to it until the test runs it.</summary>
    private sealed class QueuedContext : SynchronizationContext
    {
        /// <summary>What was posted.</summary>
        private readonly Queue<PostedWork> _posted = [];

        /// <summary>Gets the number of callbacks waiting.</summary>
        internal int Pending => _posted.Count;

        /// <inheritdoc/>
        public override void Post(SendOrPostCallback d, object? state) => _posted.Enqueue(new(d, state));

        /// <summary>Runs everything posted.</summary>
        internal void RunAll()
        {
            while (_posted.Count > 0)
            {
                var posted = _posted.Dequeue();
                posted.Work(posted.State);
            }
        }
    }

    /// <summary>One step of the mailbox.</summary>
    /// <param name="Action">What happened.</param>
    /// <param name="Seconds">A place or length, in seconds.</param>
    /// <param name="Flag">Whether the worker waits, or whether the media has video and sound.</param>
    /// <param name="Text">A reason, or a reason for the way of decoding.</param>
    private sealed record MailStep(MailAction Action, double Seconds, bool Flag, string Text);

    /// <summary>A callback posted to the queued context, with the state it was posted with.</summary>
    /// <param name="Work">The callback.</param>
    /// <param name="State">The state.</param>
    private sealed record PostedWork(SendOrPostCallback Work, object? State);
}
