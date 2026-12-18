// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a separator keeps its common settings and is left unchanged by input.</summary>
public sealed class SeparatorMemberTests
{
    /// <summary>A width other than the default.</summary>
    private const double HairlineWidth = 2;

    /// <summary>Verifies that a new separator is enabled, visible, sized by layout and not in a tree.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_IsEnabledVisibleAndUnparented()
    {
        using var separator = new Separator();

        using (Assert.Multiple())
        {
            await Assert.That(separator.IsEnabled).IsTrue();
            await Assert.That(separator.IsVisible).IsTrue();
            await Assert.That(double.IsNaN(separator.Width)).IsTrue();
            await Assert.That(separator.Parent).IsNull();
        }
    }

    /// <summary>Verifies that a width and a name given to a separator read back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WidthAndName_ReadBack()
    {
        using var separator = new Separator { Width = HairlineWidth, Name = "divider" };

        using (Assert.Multiple())
        {
            await Assert.That(separator.Width).IsEqualTo(HairlineWidth);
            await Assert.That(separator.Name).IsEqualTo("divider");
        }
    }

    /// <summary>Verifies that input leaves a separator enabled and visible, as it has nothing to act on.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_LeavesItEnabledAndVisible() =>
        await Assert.That(ElementInWindow.KeepsRule(static () => new Separator(), static separator => separator.IsEnabled && separator.IsVisible)).IsTrue();
}
