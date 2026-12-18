// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.Linux.Accessibility.AtSpi;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>Checks the AT-SPI state numbers each app state stands for.</summary>
public sealed class AtSpiStateMapTests
{
    /// <summary>The AT-SPI state number of an element that can open.</summary>
    private const int ExpandableState = 9;

    /// <summary>The AT-SPI state number of an element that is closed.</summary>
    private const int CollapsedState = 5;

    /// <summary>The AT-SPI state number of an element with one line.</summary>
    private const int SingleLineState = 26;

    /// <summary>The AT-SPI state number of an element with many lines.</summary>
    private const int MultiLineState = 17;

    /// <summary>The AT-SPI state number of an element that is enabled.</summary>
    private const int EnabledState = 8;

    /// <summary>The AT-SPI state number of an element that reacts to input.</summary>
    private const int SensitiveState = 24;

    /// <summary>The AT-SPI state number of an element that is invalid.</summary>
    private const int InvalidEntryState = 36;

    /// <summary>The number of bits in each half of the state set.</summary>
    private const int HalfBits = 32;

    /// <summary>The low half of a state set.</summary>
    private const ulong LowHalf = 5;

    /// <summary>The high half of a state set.</summary>
    private const ulong HighHalf = 3;

    /// <summary>Verifies that each app state sets the AT-SPI states it stands for.</summary>
    /// <param name="state">The app state.</param>
    /// <param name="bit">One AT-SPI state number it must set.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(AccessibleStates.Enabled, EnabledState)]
    [Arguments(AccessibleStates.Enabled, SensitiveState)]
    [Arguments(AccessibleStates.Invalid, InvalidEntryState)]
    [Arguments(AccessibleStates.Showing, 25)]
    [Arguments(AccessibleStates.Focusable, 11)]
    [Arguments(AccessibleStates.Focused, 12)]
    [Arguments(AccessibleStates.Selectable, 22)]
    [Arguments(AccessibleStates.Selected, 23)]
    [Arguments(AccessibleStates.Checked, 4)]
    [Arguments(AccessibleStates.Indeterminate, 32)]
    [Arguments(AccessibleStates.Expandable, ExpandableState)]
    [Arguments(AccessibleStates.Expanded, 10)]
    [Arguments(AccessibleStates.Editable, 7)]
    [Arguments(AccessibleStates.MultiLine, MultiLineState)]
    [Arguments(AccessibleStates.Active, 1)]
    [Arguments(AccessibleStates.Modal, 16)]
    [Arguments(AccessibleStates.Busy, 3)]
    [Arguments(AccessibleStates.Required, 33)]
    [Arguments(AccessibleStates.Pressed, 20)]
    [Arguments(AccessibleStates.Horizontal, 14)]
    [Arguments(AccessibleStates.Vertical, 29)]
    [Arguments(AccessibleStates.ReadOnly, 43)]
    public async Task ToMask_SetsTheNumbersAStateStandsFor(AccessibleStates state, int bit)
    {
        var mask = AtSpiStateMap.ToMask(state, AccessibleRole.Button);

        await Assert.That((mask >> bit) & 1UL).IsEqualTo(1UL);
    }

    /// <summary>Verifies that an element that can open and is closed is also reported as collapsed, and an open one is not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToMask_ReportsAnUnexpandedExpandableElementAsCollapsed()
    {
        var closed = AtSpiStateMap.ToMask(AccessibleStates.Expandable, AccessibleRole.TreeItem);
        var open = AtSpiStateMap.ToMask(AccessibleStates.Expandable | AccessibleStates.Expanded, AccessibleRole.TreeItem);

        await Assert.That((closed >> CollapsedState) & 1UL).IsEqualTo(1UL);
        await Assert.That((open >> CollapsedState) & 1UL).IsEqualTo(0UL);
    }

    /// <summary>Verifies that a text box is a single line unless it is marked as many lines.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToMask_ReportsATextBoxAsSingleLineUnlessItIsMultiLine()
    {
        var single = AtSpiStateMap.ToMask(AccessibleStates.Editable, AccessibleRole.Edit);
        var many = AtSpiStateMap.ToMask(AccessibleStates.Editable | AccessibleStates.MultiLine, AccessibleRole.Edit);
        var other = AtSpiStateMap.ToMask(AccessibleStates.Editable, AccessibleRole.Label);

        await Assert.That((single >> SingleLineState) & 1UL).IsEqualTo(1UL);
        await Assert.That((many >> SingleLineState) & 1UL).IsEqualTo(0UL);
        await Assert.That((many >> MultiLineState) & 1UL).IsEqualTo(1UL);
        await Assert.That((other >> SingleLineState) & 1UL).IsEqualTo(0UL);
    }

    /// <summary>Verifies that the state set is sent as the low half and then the high half.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Split_GivesTheLowHalfThenTheHighHalf()
    {
        var halves = AtSpiStateMap.Split((HighHalf << HalfBits) | LowHalf);

        await Assert.That(halves).IsEquivalentTo([(uint)LowHalf, (uint)HighHalf]);
    }
}
