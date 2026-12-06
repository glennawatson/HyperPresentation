// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the colours a check box or radio button takes in each state.</summary>
public sealed class ShadesTests
{
    /// <summary>Verifies the colours of an unchecked, checked, hovered, disabled and focused mark differ as they should.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Check_FollowsTheState()
    {
        using var frame = new CpuFrame(1, 1);
        var look = TestLook.For(frame.Shapes);

        var off = Shades.Check(look, ControlState.None);
        var on = Shades.Check(look, ControlState.Checked);
        var hovered = Shades.Check(look, ControlState.Checked | ControlState.Hovered);
        var mixed = Shades.Check(look, ControlState.Mixed);
        var disabled = Shades.Check(look, ControlState.Checked | ControlState.Disabled);
        var disabledOff = Shades.Check(look, ControlState.Disabled);
        var focused = Shades.Check(look, ControlState.Checked | ControlState.Focused);

        await Assert.That(on.Fill).IsNotEqualTo(off.Fill);
        await Assert.That(hovered.Outline).IsNotEqualTo(on.Outline);
        await Assert.That(mixed.Fill).IsEqualTo(on.Fill);
        await Assert.That(disabled.Fill).IsNotEqualTo(on.Fill);
        await Assert.That(disabledOff.Fill).IsEqualTo(Shades.Check(look, ControlState.Disabled).Fill);
        await Assert.That(focused.Fill).IsEqualTo(on.Fill);
        await Assert.That(static () => Shades.Check(null!, ControlState.None)).Throws<ArgumentNullException>();
    }
}
