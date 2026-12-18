// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks an accordion keeps at most one of its sections open.</summary>
public sealed class AccordionMemberTests
{
    /// <summary>The number of sections the fuzz test makes.</summary>
    private const int Sections = 4;

    /// <summary>The most steps in one fuzz case.</summary>
    private const int MostSteps = 30;

    /// <summary>Verifies that opening a section closes the one that was open.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Expand_ASection_ClosesTheOpenOne()
    {
        using var accordion = new Accordion();
        var general = new Expander { Header = "General" };
        var advanced = new Expander { Header = "Advanced" };
        accordion.Add(general);
        accordion.Add(advanced);
        general.Expand(true);

        advanced.Expand(true);

        using (Assert.Multiple())
        {
            await Assert.That(general.IsExpanded).IsFalse();
            await Assert.That(advanced.IsExpanded).IsTrue();
        }
    }

    /// <summary>Verifies that sections that are not in the accordion do not close each other.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Expand_SectionsOutsideAnAccordion_StayOpenTogether()
    {
        using var first = new Expander();
        using var second = new Expander();

        first.Expand(true);
        second.Expand(true);

        using (Assert.Multiple())
        {
            await Assert.That(first.IsExpanded).IsTrue();
            await Assert.That(second.IsExpanded).IsTrue();
        }
    }

    /// <summary>Verifies that closing the others needs a section to keep open.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CloseOthers_WithNoSection_Throws()
    {
        using var accordion = new Accordion();

        await Assert.That(() => accordion.CloseOthers(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that after any opening and closing of sections, no more than one is open.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyOpenAndClose_LeavesAtMostOneSectionOpen()
    {
        var cases = 0;
        Gen.Select(Gen.Int[0, Sections - 1], Gen.Bool, static (pick, open) => new Toggle(pick, open)).Array[0, MostSteps].Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref cases);
                using var accordion = new Accordion();
                var sections = new Expander[Sections];
                for (var index = 0; index < Sections; index++)
                {
                    sections[index] = new();
                    accordion.Add(sections[index]);
                }

                foreach (var step in steps)
                {
                    sections[step.Pick].Expand(step.Open);
                    if (sections.Count(static section => section.IsExpanded) > 1)
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that keys and clicks sent to an accordion never leave two sections open.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_LeavesAtMostOneSectionOpen() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () =>
            {
                var accordion = new Accordion();
                accordion.Add(new Expander { Header = "One" });
                accordion.Add(new Expander { Header = "Two" });
                accordion.Add(new Expander { Header = "Three" });
                return accordion;
            },
            static accordion => accordion.Children.OfType<Expander>().Count(static section => section.IsExpanded) <= 1)).IsTrue();

    /// <summary>One opening or closing of a section.</summary>
    /// <param name="Pick">Which section.</param>
    /// <param name="Open">Whether it is opened rather than closed.</param>
    private sealed record Toggle(int Pick, bool Open);
}
