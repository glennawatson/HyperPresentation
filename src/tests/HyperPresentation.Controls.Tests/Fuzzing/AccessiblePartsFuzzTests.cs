// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the registry of ids given to the parts of elements against a dictionary, over any run of asking, forgetting and clearing.</summary>
public sealed class AccessiblePartsFuzzTests
{
    /// <summary>The number of elements asked about.</summary>
    private const int Elements = 3;

    /// <summary>The most steps in a run.</summary>
    private const int MostSteps = 24;

    /// <summary>The side of the window.</summary>
    private const int Side = 100;

    /// <summary>The farthest past the parts an index or id is asked for.</summary>
    private const int Beyond = 50;

    /// <summary>The kinds of step.</summary>
    private enum PartAction
    {
        /// <summary>The ids of an element's parts are asked for.</summary>
        IdsOf = 0,

        /// <summary>The id of one part is asked for.</summary>
        IdOf = 1,

        /// <summary>An element is forgotten.</summary>
        Forget = 2,

        /// <summary>Everything is forgotten.</summary>
        Clear = 3,

        /// <summary>An id is looked up.</summary>
        Address = 4,
    }

    /// <summary>Gets one step.</summary>
    private static Gen<PartStep> Steps { get; } = Gen.Select(
        Gen.Enum<PartAction>(),
        Gen.Int[0, Elements - 1],
        Gen.Int[-2, Beyond],
        static (action, pick, number) => new PartStep(action, pick, number));

    /// <summary>Verifies the ids are the same each time an element is asked about, never shared by two parts, never reused after being forgotten, and each id leads back to its part.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRun_AgreesWithADictionaryOfIds()
    {
        var checkedCases = 0;
        Steps.Array[1, MostSteps].Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var calendars = new[] { new CalendarView(), new CalendarView(), new CalendarView() };
                using var driver = new ElementDriver(new Column(), Side, Side);
                using var tree = ElementAccessibility.Attach(driver.Host);
                var model = new PartsModel(new(), tree);
                foreach (var step in steps)
                {
                    if (!model.Act(calendars[step.Pick], step))
                    {
                        return false;
                    }
                }

                foreach (var calendar in calendars)
                {
                    calendar.Dispose();
                }

                return true;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies a missing tree or element is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IdsOf_MissingTreeOrElement_IsRefused()
    {
        using var calendar = new CalendarView();
        using var driver = new ElementDriver(new Column(), Side, Side);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var parts = new AccessibleParts();

        using (Assert.Multiple())
        {
            await Assert.That(() => parts.IdsOf(null!, calendar)).Throws<ArgumentNullException>();
            await Assert.That(() => parts.IdsOf(tree, null!)).Throws<ArgumentNullException>();
        }
    }

    /// <summary>One step of a run.</summary>
    /// <param name="Action">What happens.</param>
    /// <param name="Pick">Which element it is for.</param>
    /// <param name="Number">An index of a part, or an id to look up.</param>
    private sealed record PartStep(PartAction Action, int Pick, int Number);

    /// <summary>The registry with the plain dictionary of what it should hold.</summary>
    /// <param name="Parts">The registry.</param>
    /// <param name="Tree">The tree that gives out ids.</param>
    private sealed record PartsModel(AccessibleParts Parts, ElementAccessibility Tree)
    {
        /// <summary>Gets what the registry should hold, by element.</summary>
        private Dictionary<CalendarView, int[]> Known { get; } = [];

        /// <summary>Gets every id the registry has ever given out.</summary>
        private HashSet<int> EverSeen { get; } = [];

        /// <summary>Does one step and checks it against the dictionary.</summary>
        /// <param name="calendar">The element the step is for.</param>
        /// <param name="step">The step.</param>
        /// <returns><see langword="false"/> when the registry broke a rule.</returns>
        internal bool Act(CalendarView calendar, PartStep step)
        {
            switch (step.Action)
            {
                case PartAction.IdsOf:
                {
                    return Ask(calendar);
                }

                case PartAction.IdOf:
                {
                    var id = Parts.IdOf(Tree, calendar, step.Number);
                    return Ask(calendar) && id == ((uint)step.Number < (uint)Known[calendar].Length ? Known[calendar][step.Number] : -1);
                }

                case PartAction.Forget:
                {
                    return Forget(calendar);
                }

                case PartAction.Clear:
                {
                    return Clear();
                }

                default:
                {
                    return Look(step.Number);
                }
            }
        }

        /// <summary>Asks for an element's ids and checks they are fresh the first time and the same after.</summary>
        /// <param name="calendar">The element.</param>
        /// <returns><see langword="true"/> when they are.</returns>
        private bool Ask(CalendarView calendar)
        {
            var ids = Parts.IdsOf(Tree, calendar);
            if (Known.TryGetValue(calendar, out var kept))
            {
                return ids.AsSpan().SequenceEqual(kept);
            }

            Known[calendar] = ids;
            var fresh = true;
            foreach (var id in ids)
            {
                fresh &= EverSeen.Add(id);
            }

            return fresh && ids.Length == ((IAccessibleParts)calendar).PartCount;
        }

        /// <summary>Forgets an element and checks its ids are gone and the others stay.</summary>
        /// <param name="calendar">The element.</param>
        /// <returns><see langword="true"/> when they are.</returns>
        private bool Forget(CalendarView calendar)
        {
            _ = Known.Remove(calendar, out var gone);
            Parts.Forget(calendar);
            var forgotten = gone is null || Array.TrueForAll(gone, id => !Parts.TryAddress(id, out _));
            return forgotten && Known.Values.All(ids => Array.TrueForAll(ids, id => Parts.TryAddress(id, out _)));
        }

        /// <summary>Clears the registry and checks every id is gone.</summary>
        /// <returns><see langword="true"/> when they are.</returns>
        private bool Clear()
        {
            int[] all = [.. Known.Values.SelectMany(static ids => ids)];
            Parts.Clear();
            Known.Clear();
            return Array.TrueForAll(all, id => !Parts.TryAddress(id, out _));
        }

        /// <summary>Looks up an id and checks it leads to the element and place that hold it.</summary>
        /// <param name="id">The id.</param>
        /// <returns><see langword="true"/> when it does.</returns>
        private bool Look(int id)
        {
            var found = Parts.TryAddress(id, out var address);
            var holder = Known.FirstOrDefault(pair => Array.IndexOf(pair.Value, id) >= 0);
            return found == (holder.Key is not null) && (!found || (ReferenceEquals(address.Owner, holder.Key) && Array.IndexOf(holder.Value, id) == address.Index));
        }
    }
}
