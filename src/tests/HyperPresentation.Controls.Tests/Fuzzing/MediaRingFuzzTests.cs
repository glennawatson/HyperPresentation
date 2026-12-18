// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the ring of media slots against a plain model of queues: the free slots, the rented ones, the ready ones and the taken ones.</summary>
public sealed class MediaRingFuzzTests
{
    /// <summary>The most slots in a ring.</summary>
    private const int MostSlots = 6;

    /// <summary>The most steps in one case.</summary>
    private const int MostSteps = 40;

    /// <summary>The kinds of step.</summary>
    private enum RingAction
    {
        /// <summary>Rents a free slot.</summary>
        Rent = 0,

        /// <summary>Marks a rented slot ready.</summary>
        Publish = 1,

        /// <summary>Takes the oldest ready slot.</summary>
        Take = 2,

        /// <summary>Looks at the oldest ready slot.</summary>
        Peek = 3,

        /// <summary>Gives a taken slot back.</summary>
        Release = 4,

        /// <summary>Says no more will be ready.</summary>
        Complete = 5,

        /// <summary>Makes every slot free again.</summary>
        Restart = 6,

        /// <summary>Waits for a ready slot.</summary>
        Wait = 7,
    }

    /// <summary>Gets a ring size and the steps to run on it.</summary>
    private static Gen<RingCase> Cases { get; } = Gen.Select(
        Gen.Int[1, MostSlots],
        Gen.Frequency((FuzzCounts.Common, Gen.Enum<RingAction>()), (FuzzCounts.Rare, Gen.Const(RingAction.Restart))).Array[1, MostSteps],
        static (slots, steps) => new RingCase(slots, steps));

    /// <summary>Verifies that the ring hands out, readies, takes and releases slots in the order the model says, and never hands out a slot twice at once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySteps_FollowTheQueueModel()
    {
        var checkedCases = 0;
        await Cases.SampleAsync(
            async ringCase =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var model = new RingModel(ringCase.Slots);
                foreach (var action in ringCase.Steps)
                {
                    if (!await model.Apply(action))
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that every slot of a new ring is free in order, and that the slots are separate objects.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ANewRing_HasEveryDistinctSlotFree()
    {
        var checkedCases = 0;
        await Gen.Int[1, MostSlots].SampleAsync(
            async capacity =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var ring = new MediaRing<object>(capacity);
                for (var expected = 0; expected < capacity; expected++)
                {
                    if (await ring.RentAsync(CancellationToken.None) != expected)
                    {
                        return false;
                    }
                }

                return ring.Slots.Length == capacity && ring.Slots.Distinct().Count() == capacity && !ring.TryTake(out _);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>The plain model of a ring, with a real ring beside it that each step is done to.</summary>
    private sealed class RingModel
    {
        /// <summary>The ring under test.</summary>
        private readonly MediaRing<object> _ring;

        /// <summary>The number of slots.</summary>
        private readonly int _slots;

        /// <summary>The slots rented and not yet published.</summary>
        private readonly Queue<int> _rented = new();

        /// <summary>The slots published and not yet taken.</summary>
        private readonly Queue<int> _ready = new();

        /// <summary>The slots taken and not yet released.</summary>
        private readonly Queue<int> _taken = new();

        /// <summary>The free slots, oldest first.</summary>
        private Queue<int> _free;

        /// <summary>Whether no more slots will be marked ready.</summary>
        private bool _complete;

        /// <summary>Initializes a new instance of the <see cref="RingModel"/> class.</summary>
        /// <param name="slots">The number of slots.</param>
        internal RingModel(int slots)
        {
            _slots = slots;
            _ring = new(slots);
            _free = new(Enumerable.Range(0, slots));
        }

        /// <summary>Does one step to the ring and to the model.</summary>
        /// <param name="action">The step.</param>
        /// <returns><see langword="true"/> when the ring answered as the model says.</returns>
        internal async Task<bool> Apply(RingAction action)
        {
            switch (action)
            {
                case RingAction.Rent when _free.Count > 0:
                {
                    var slot = await _ring.RentAsync(CancellationToken.None);
                    _rented.Enqueue(slot);
                    return slot == _free.Dequeue();
                }

                case RingAction.Publish when _rented.Count > 0:
                {
                    var slot = _rented.Dequeue();
                    _ring.Publish(slot);
                    if (!_complete)
                    {
                        _ready.Enqueue(slot);
                    }

                    return true;
                }

                case RingAction.Take:
                {
                    var took = _ring.TryTake(out var slot);
                    return Agrees(took, slot) && Move(took);
                }

                case RingAction.Peek:
                {
                    var peeked = _ring.TryPeek(out var slot);
                    return Agrees(peeked, slot);
                }

                case RingAction.Wait when _ready.Count > 0 || _complete:
                {
                    return await _ring.WaitReadyAsync(CancellationToken.None) == _ready.Count > 0;
                }

                default:
                {
                    Change(action);
                    return true;
                }
            }
        }

        /// <summary>Does the steps that only change what the ring holds.</summary>
        /// <param name="action">The step.</param>
        private void Change(RingAction action)
        {
            switch (action)
            {
                case RingAction.Release when _taken.Count > 0:
                {
                    var slot = _taken.Dequeue();
                    _ring.Release(slot);
                    _free.Enqueue(slot);
                    break;
                }

                case RingAction.Complete:
                {
                    _ring.Complete();
                    _complete = true;
                    break;
                }

                case RingAction.Restart:
                {
                    _ring.Restart();
                    _free = new(Enumerable.Range(0, _slots));
                    _rented.Clear();
                    _ready.Clear();
                    _taken.Clear();
                    _complete = false;
                    break;
                }

                default:
                {
                    break;
                }
            }
        }

        /// <summary>Checks the ring's answer to a take or peek against the oldest ready slot.</summary>
        /// <param name="found">Whether the ring found a slot.</param>
        /// <param name="slot">The slot it found.</param>
        /// <returns><see langword="true"/> when it agrees with the model.</returns>
        private bool Agrees(bool found, int slot) => found == _ready.Count > 0 && (!found || slot == _ready.Peek());

        /// <summary>Moves the oldest ready slot to the taken ones after a take.</summary>
        /// <param name="took">Whether the take found a slot.</param>
        /// <returns><see langword="true"/> always.</returns>
        private bool Move(bool took)
        {
            if (took)
            {
                _taken.Enqueue(_ready.Dequeue());
            }

            return true;
        }
    }

    /// <summary>A ring's size and the steps to run on it.</summary>
    /// <param name="Slots">The number of slots.</param>
    /// <param name="Steps">The steps.</param>
    private sealed record RingCase(int Slots, RingAction[] Steps);
}
