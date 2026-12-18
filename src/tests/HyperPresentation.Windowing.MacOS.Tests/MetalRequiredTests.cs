// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Metal;

namespace HyperPresentation.Windowing.Tests;

/// <summary>How the Metal backend reports an object Metal would not make. It needs no Mac, so it runs everywhere.</summary>
public sealed class MetalRequiredTests
{
    /// <summary>Verifies that an object Metal made is passed through.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Made_Object_IsReturned()
    {
        var made = new object();

        await Assert.That(MetalRequired.Made(made, "command buffer")).IsSameReferenceAs(made);
    }

    /// <summary>Verifies that no object is reported as an invalid operation that names what was not made.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Made_Nothing_ThrowsAndNamesTheObject()
    {
        var thrown = await Assert.That(static () => MetalRequired.Made<object>(null, "blit encoder")).Throws<InvalidOperationException>();

        await Assert.That(thrown?.Message).Contains("blit encoder");
    }
}
