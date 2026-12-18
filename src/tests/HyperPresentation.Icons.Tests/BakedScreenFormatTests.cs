// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Icons;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks a screen baked in several formats gives each render back end the bake it reads.</summary>
public sealed class BakedScreenFormatTests
{
    /// <summary>Verifies the bake a back end reads is found among the screen's formats.</summary>
    /// <param name="target">The back end.</param>
    /// <param name="format">The format of the bake it takes.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(BakeTarget.Vulkan, BakeTarget.Vulkan)]
    [Arguments(BakeTarget.Cpu, BakeTarget.Vulkan)]
    [Arguments(BakeTarget.Direct3D11, BakeTarget.Vulkan)]
    [Arguments(BakeTarget.Direct3D12, BakeTarget.Direct3D12)]
    [Arguments(BakeTarget.Metal, BakeTarget.Metal)]
    public async Task For_AScreenOfEveryFormat_GivesTheOneTheBackEndReads(BakeTarget target, BakeTarget format)
    {
        var screen = Screen(BakeTarget.Vulkan) with { OtherFormats = [Screen(BakeTarget.Direct3D12), Screen(BakeTarget.Metal)] };

        await Assert.That(screen.For(target)!.Target).IsEqualTo(format);
    }

    /// <summary>Verifies a screen with no bake in the back end's format gives none, and a set of that back end refuses it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task For_AFormatTheScreenHasNot_GivesNoneAndOpenRefusesIt()
    {
        var screen = Screen(BakeTarget.Vulkan) with { OtherFormats = [Screen(BakeTarget.Direct3D12)] };
        using var set = new IconSet(BakeTarget.Metal);

        await Assert.That(screen.For(BakeTarget.Metal)).IsNull();
        await Assert.That(() => set.Open(screen)).Throws<InvalidDataException>();
    }

    /// <summary>Verifies a set opens the other format's bake of a screen, not the screen's own.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_AScreenWithAnotherFormat_TakesThatFormatsIcons()
    {
        var screen = Screen(BakeTarget.Vulkan) with { OtherFormats = [new(IconSamples.Screen, BakeTarget.Metal, [], static _ => default)] };
        using var set = new IconSet(BakeTarget.Metal);

        using var lease = set.Open(screen);

        await Assert.That(set.Count).IsEqualTo(0);
    }

    /// <summary>Makes a screen baked for a format, with an icon whose bytes are never to be read.</summary>
    /// <param name="target">The format.</param>
    /// <returns>The screen.</returns>
    private static BakedScreen Screen(BakeTarget target) => new(IconSamples.Screen, target, [IconSamples.Mark], static _ => default);
}
