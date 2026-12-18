// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Declarative;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the mark that names the part of a control that takes children.</summary>
public sealed class ContentElementAttributeTests
{
    /// <summary>Verifies the mark keeps the property it names.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Property_IsTheOneNamed() => await Assert.That(new ContentElementAttribute("Results").Property).IsEqualTo("Results");
}
