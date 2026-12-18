// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the writing modes every defined value and checks the options keep each of them.</summary>
public sealed class WritingModeFuzzTests
{
    /// <summary>Verifies every writing mode is named and parses back, and options made with it keep it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyMode_IsNamedAndKeptByTheOptions()
    {
        var cases = new CaseCount();
        Gen.Enum<WritingMode>().Sample(
            mode =>
            {
                _ = cases.Add();
                return EnumValues.IsNamedAndParses(mode) && new ShapingOptions(mode).WritingMode == mode;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
