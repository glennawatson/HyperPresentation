// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a breadcrumb signals the crumbs that are links, which is every crumb but the last, and keeps its keyboard focus on a link.</summary>
public sealed class BreadcrumbMemberTests
{
    /// <summary>The most crumbs the fuzz test makes.</summary>
    private const int MostCrumbs = 8;

    /// <summary>The most crumbs a path in the example tests has.</summary>
    private const int PathLength = 3;

    /// <summary>The first crumb.</summary>
    private const string Home = "Home";

    /// <summary>The second crumb.</summary>
    private const string Projects = "Projects";

    /// <summary>The third crumb.</summary>
    private const string Report = "Report";

    /// <summary>Verifies that activating a crumb that is a link signals its place, and the last crumb, which is not a link, signals nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Activate_SignalsLinksButNotTheLastCrumb()
    {
        using var crumbs = new Breadcrumb { Items = [Home, Projects, Report] };
        var seen = new List<int>();
        using var watch = crumbs.Activated.SubscribeSafe(seen.Add);

        crumbs.Activate(1);
        crumbs.Activate(PathLength - 1);
        crumbs.Activate(-1);

        await Assert.That(seen).IsEquivalentTo([1]);
    }

    /// <summary>Verifies that a disabled breadcrumb signals nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Activate_WhenDisabled_SignalsNothing()
    {
        using var crumbs = new Breadcrumb { Items = [Home, Projects], IsEnabled = false };
        var signals = 0;
        using var watch = crumbs.Activated.SubscribeSafe(_ => signals++);

        crumbs.Activate(0);

        await Assert.That(signals).IsEqualTo(0);
    }

    /// <summary>Verifies that keyboard focus starts on the last link, and a missing list of items becomes empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Items_PutFocusOnTheLastLink_AndNullBecomesEmpty()
    {
        using var crumbs = new Breadcrumb { Items = [Home, Projects, Report] };
        var focus = crumbs.FocusCrumb;

        crumbs.Items = null!;

        using (Assert.Multiple())
        {
            await Assert.That(focus).IsEqualTo(1);
            await Assert.That(crumbs.Items.Count).IsEqualTo(0);
            await Assert.That(crumbs.FocusCrumb).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that for any list of crumbs and any index, a signal comes exactly when the index is a link, and focus starts on a link.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCrumbsAndIndex_SignalExactlyTheLinks()
    {
        var cases = 0;
        Gen.Select(Gen.Int[0, MostCrumbs], PropertyValues.Int).Sample(
            (count, index) =>
            {
                _ = Interlocked.Increment(ref cases);
                using var crumbs = new Breadcrumb { Items = Enumerable.Range(0, count).Select(static place => $"Crumb {place}").ToArray() };
                var seen = new List<int>();
                using var watch = crumbs.Activated.SubscribeSafe(seen.Add);
                crumbs.Activate(index);
                return seen.SequenceEqual(index >= 0 && index < count - 1 ? [index] : []) && crumbs.FocusCrumb >= 0 && crumbs.FocusCrumb <= Math.Max(0, count - 1);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that keys and clicks keep the focused crumb on a crumb that exists.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsTheFocusedCrumbOnACrumb() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new Breadcrumb { Items = [Home, Projects, Report] },
            static crumbs => crumbs.FocusCrumb >= 0 && crumbs.FocusCrumb < crumbs.Items.Count)).IsTrue();
}
