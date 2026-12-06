// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.Linux.Accessibility.AtSpi;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>Checks the AT-SPI numbers and names of roles, including a role the table does not know.</summary>
public sealed class AtSpiRolesTests
{
    /// <summary>A role value no role has.</summary>
    private const int UnknownRole = 9999;

    /// <summary>Verifies that a role the table does not know is reported as unknown.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnlistedRole_IsReportedAsUnknown()
    {
        const AccessibleRole role = (AccessibleRole)UnknownRole;

        await Assert.That(AtSpiRoles.GetNumber(role)).IsEqualTo(AtSpiRoles.Unknown);
        await Assert.That(AtSpiRoles.GetName(role)).IsEqualTo("unknown");
    }
}
