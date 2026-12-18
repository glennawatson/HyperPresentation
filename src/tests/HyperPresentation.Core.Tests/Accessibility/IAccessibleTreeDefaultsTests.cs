// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Accessibility;
using HyperPresentation.Testing;

namespace HyperPresentation.Core.Tests.Accessibility;

/// <summary>Tests what a tree answers for the members it need not write itself.</summary>
public sealed class IAccessibleTreeDefaultsTests
{
    /// <summary>A number set on a value.</summary>
    private const double Level = 1;

    /// <summary>Verifies that a tree with no values or carets of its own refuses a number and gives no caret.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Defaults_RefuseANumberAndGiveNoCaret()
    {
        IAccessibleTree[] trees = [new FakeAccessibleTree()];

        await Assert.That(trees[0].SetValue(FakeAccessibleTree.PageId, Level)).IsFalse();
        await Assert.That(trees[0].CaretBoundsOf(FakeAccessibleTree.FirstLineId)).IsNull();
    }
}
