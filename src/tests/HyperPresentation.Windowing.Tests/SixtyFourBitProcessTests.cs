// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks that only a 64 bit process is let through to the native structures laid out for 64 bit pointers.</summary>
public sealed class SixtyFourBitProcessTests
{
    /// <summary>Verifies that a 32 bit process is refused with <see cref="PlatformNotSupportedException"/>.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Require_ThirtyTwoBitProcess_IsRefused() =>
        await Assert.That(static () => SixtyFourBitProcess.Require(false)).Throws<PlatformNotSupportedException>();

    /// <summary>Verifies that a 64 bit process is let through.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Require_SixtyFourBitProcess_IsLetThrough()
    {
        SixtyFourBitProcess.Require(true);

        await Assert.That(Environment.Is64BitProcess).IsTrue();
    }

    /// <summary>Verifies that the check of this process lets it through, as every test host here is a 64 bit process.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Require_ThisProcess_IsLetThrough()
    {
        SixtyFourBitProcess.Require();

        await Assert.That(Environment.Is64BitProcess).IsTrue();
    }

    /// <summary>Verifies that for any answer to "is the process 64 bit", the check throws exactly when the answer is no.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Require_AnyAnswer_ThrowsOnlyForAThirtyTwoBitProcess()
    {
        var checkedCases = 0;
        Gen.Bool.Sample(
            sixtyFourBit =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                try
                {
                    SixtyFourBitProcess.Require(sixtyFourBit);
                    return sixtyFourBit;
                }
                catch (PlatformNotSupportedException)
                {
                    return !sixtyFourBit;
                }
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
