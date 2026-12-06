// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks what a pass does when it does not override the interface's default members: draws whole, opaque and keeps nothing.</summary>
public sealed class IFramePassTests
{
    /// <summary>The opacity the defaults ignore.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>Verifies that clipping, fading and keeping do nothing by default and a trial of keeping is never accepted.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Defaults_DrawWholeAndKeepNothing()
    {
        var stub = new StubFramePass();

        var trial = Run(stub);

        await Assert.That(trial).IsEqualTo("False,False");
        await Assert.That(stub.RequiredCalls).IsEqualTo(0);
    }

    /// <summary>Calls each default member of a pass.</summary>
    /// <param name="pass">The pass.</param>
    /// <returns>What the two trial calls answered.</returns>
    private static string Run(IFramePass pass)
    {
        pass.SetClip(new(0, 0, 1, 1));
        pass.ClearClip();
        pass.SetOpacity(HalfOpacity);
        var began = pass.BeginKeptTrial();
        pass.BeginKeptGroup();
        pass.EndKeptGroup();
        return $"{began},{pass.EndKeptTrial()}";
    }
}
