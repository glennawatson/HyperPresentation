// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks that the environment may override the render backend an application asked for.</summary>
public sealed class RenderBackendChoicesChooseTests
{
    /// <summary>The variable that overrides the choice.</summary>
    private const string Variable = "HYPERPRESENTATION_RENDER_BACKEND";

    /// <summary>Verifies that the choice is the environment's when it names one, and the application's otherwise.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_PrefersTheEnvironmentsName()
    {
        var expected = RenderBackendChoices.Parse(Environment.GetEnvironmentVariable(Variable)) ?? RenderBackendPreference.Vulkan;

        await Assert.That(RenderBackendChoices.Choose(RenderBackendPreference.Vulkan)).IsEqualTo(expected);
    }
}
