// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the cmap formats every defined value, which are the format numbers of the specification.</summary>
public sealed class CmapFormatFuzzTests
{
    /// <summary>Verifies every format is named and parses back, and a subtable that starts with its number is one the reader supports.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyFormat_IsNamedAndSupportedByItsNumber()
    {
        var cases = new CaseCount();
        Gen.Enum<CmapFormat>().Sample(
            format =>
            {
                _ = cases.Add();
                var number = (int)format;
                byte[] subtable = [(byte)(number >> 8), (byte)number, 0, 0];
                return EnumValues.IsNamedAndParses(format) && TrueTypeCmap.IsSupported(subtable, 0);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
