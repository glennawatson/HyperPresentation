// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a busy indicator starts active, can be stopped, and keeps its text.</summary>
public sealed class BusyIndicatorMemberTests
{
    /// <summary>The text shown while busy.</summary>
    private const string Loading = "Loading files";

    /// <summary>Verifies that a new indicator is active with no text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_IsActiveWithNoText()
    {
        using var indicator = new BusyIndicator();

        using (Assert.Multiple())
        {
            await Assert.That(indicator.IsActive).IsTrue();
            await Assert.That(indicator.Text).IsEmpty();
        }
    }

    /// <summary>Verifies that stopping and restarting the indicator reads back, and the text stays as it was.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsActive_StopAndRestart_KeepsTheText()
    {
        using var indicator = new BusyIndicator { Text = Loading };

        indicator.IsActive = false;
        var stopped = indicator.IsActive;
        indicator.IsActive = true;

        using (Assert.Multiple())
        {
            await Assert.That(stopped).IsFalse();
            await Assert.That(indicator.IsActive).IsTrue();
            await Assert.That(indicator.Text).IsEqualTo(Loading);
        }
    }

    /// <summary>Verifies that any text is kept as given, with a missing text becoming empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyText_IsKeptAsGiven()
    {
        var cases = 0;
        FuzzInputs.Text.Sample(
            text =>
            {
                _ = Interlocked.Increment(ref cases);
                using var indicator = new BusyIndicator { Text = text! };
                return indicator.Text == (text ?? string.Empty);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that input does not stop the indicator or change its text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_LeavesItActiveWithItsText() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new BusyIndicator { Text = Loading },
            static indicator => indicator.IsActive && indicator.Text == Loading)).IsTrue();
}
