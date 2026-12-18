// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes <see cref="BakedResources"/> with any icon ids.</summary>
public sealed class BakedResourcesFuzzTests
{
    /// <summary>Verifies that a resource's name holds the id, and that an assembly without it is refused as invalid data.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Source_AnyMissingId_IsRefused()
    {
        var checkedCases = 0;
        Gen.String.Sample(
            id =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var name = BakedResources.NameOf(id);
                if (!name.Contains(id, StringComparison.Ordinal) || !name.EndsWith(".hpic", StringComparison.Ordinal))
                {
                    return false;
                }

                try
                {
                    _ = BakedResources.Source(typeof(BakedResourcesFuzzTests).Assembly, [id]);
                    return false;
                }
                catch (InvalidDataException)
                {
                    return true;
                }
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
