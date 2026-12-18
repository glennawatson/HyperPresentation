// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Linux;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.App.Linux.Tests;

/// <summary>Checks what Linux windows tell the controls about their desktop.</summary>
public sealed class LinuxTraitsTests
{
    /// <summary>Verifies that a desktop's name picks its conventions.</summary>
    /// <param name="desktop">The desktop's name.</param>
    /// <param name="kde">Whether KDE's conventions are expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("KDE", true)]
    [Arguments("plasma:kde", true)]
    [Arguments("ubuntu:GNOME", false)]
    [Arguments(null, false)]
    public async Task For_ReadsTheDesktop(string? desktop, bool kde)
    {
        var traits = LinuxTraits.For(desktop);

        using (Assert.Multiple())
        {
            await Assert.That(traits.Conventions).IsEqualTo(kde ? InputConventions.Kde : InputConventions.Gnome);
            await Assert.That(traits.GpuBackend).IsEqualTo(RenderBackendKind.Vulkan);
        }
    }

    /// <summary>Verifies that any desktop name gives KDE's conventions exactly when it holds KDE, and the environment's name is read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task For_AnyDesktop_PicksKdeOrGnome()
    {
        var checkedCases = 0;
        Gen.String.Null().Sample(
            desktop =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var kde = desktop?.Contains("kde", StringComparison.OrdinalIgnoreCase) == true;
                return LinuxTraits.For(desktop).Conventions == (kde ? InputConventions.Kde : InputConventions.Gnome);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
        await Assert.That(LinuxTraits.FromEnvironment()).IsEqualTo(LinuxTraits.For(Environment.GetEnvironmentVariable("XDG_CURRENT_DESKTOP")));
    }
}
