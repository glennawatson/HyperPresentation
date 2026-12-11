// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.Linux.Accessibility.AtSpi;
using HyperPresentation.Platform.Windows.Accessibility.Uia;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Checks that every accessible role has its own name on each platform's screen reader interface, so no control reads as unknown.
/// Each platform's check runs on that platform; the AppKit check is in the macOS platform tests.
/// </summary>
public sealed class RoleCoverageTests
{
    /// <summary>Verifies that AT-SPI names every role but the unknown one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryRole_IsNamedOnAtSpi() =>
        await Assert.That(Missing(static role => AtSpiRoles.GetNumber(role) == AtSpiRoles.Unknown)).IsEmpty();

    /// <summary>Verifies that UI Automation names every role but the unknown one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryRole_IsNamedOnUiAutomation()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("UI Automation is checked on Windows.");
            return;
        }

        await Assert.That(MissingOnUiAutomation()).IsEmpty();
    }

    /// <summary>Lists the roles UI Automation leaves unnamed.</summary>
    /// <returns>The roles.</returns>
    [SupportedOSPlatform("windows")]
    private static List<AccessibleRole> MissingOnUiAutomation() => Missing(static role => UiaRoles.ControlTypeOf(role) == UiaControlType.Custom);

    /// <summary>Lists the roles, but the unknown one, that a platform leaves unnamed.</summary>
    /// <param name="unnamed">Whether the platform leaves a role unnamed.</param>
    /// <returns>The roles left unnamed.</returns>
    private static List<AccessibleRole> Missing(Func<AccessibleRole, bool> unnamed) =>
        [.. Enum.GetValues<AccessibleRole>().Where(role => role != AccessibleRole.Unknown && unnamed(role))];
}
