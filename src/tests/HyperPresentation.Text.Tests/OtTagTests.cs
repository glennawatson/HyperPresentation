// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks that OpenType tags are made from text, padded with spaces.</summary>
public sealed class OtTagTests
{
    /// <summary>A letter e with an acute accent, outside the characters a tag holds.</summary>
    private const char AccentedE = (char)0xE9;

    /// <summary>Verifies that a short tag is padded with spaces, and a character no tag can hold becomes a space.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Of_PadsWithSpaces()
    {
        using (Assert.Multiple())
        {
            await Assert.That(OtTag.Of("ab")).IsEqualTo(OtTag.Of("ab  "));
            await Assert.That(OtTag.Of($"a{AccentedE}b")).IsEqualTo(OtTag.Of("a b"));
        }
    }
}
