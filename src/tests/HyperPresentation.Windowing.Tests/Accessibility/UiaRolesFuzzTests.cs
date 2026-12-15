// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.Windows.Accessibility.Uia;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>
/// Fuzzes how any role, landmark name and heading level becomes a UI Automation number. The mapping is plain managed code, so this runs
/// on every system; the class carries the Windows annotation only because the assembly it tests does.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class UiaRolesFuzzTests
{
    /// <summary>The UI Automation number of the custom landmark.</summary>
    private const int CustomLandmark = 80_000;

    /// <summary>The UI Automation number of the last named landmark, search.</summary>
    private const int LastLandmark = 80_004;

    /// <summary>The UI Automation number of a first level heading.</summary>
    private const int FirstHeading = 80_051;

    /// <summary>The UI Automation number of a ninth level heading, the deepest there is.</summary>
    private const int LastHeading = 80_059;

    /// <summary>Verifies that any role number, including ones past the last role, becomes a control type UI Automation defines.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRole_BecomesADefinedControlType()
    {
        var checkedCases = 0;
        Gen.Int.Sample(
            number =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var type = UiaRoles.ControlTypeOf((AccessibleRole)number);
                return type != UiaControlType.None && Enum.IsDefined(type);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that any landmark name becomes a landmark number, and that a name UI Automation does not know is the custom one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyLandmark_BecomesALandmarkNumber()
    {
        var checkedCases = 0;
        Gen.String.Sample(
            name =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var number = UiaRoles.LandmarkNumber(name);
                var known = name is "main" or "navigation" or "search" or "form";
                return number is >= CustomLandmark and <= LastLandmark && known == (number != CustomLandmark);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that any heading level becomes a heading number in range, and that a deeper level never gives a smaller number.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyHeadingLevel_IsHeldInRangeAndOrder()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int, Gen.Int).Sample(
            (first, second) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var shallow = UiaRoles.HeadingLevelNumber(Math.Min(first, second));
                var deep = UiaRoles.HeadingLevelNumber(Math.Max(first, second));
                return shallow is >= FirstHeading and <= LastHeading && deep is >= FirstHeading and <= LastHeading && shallow <= deep;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
