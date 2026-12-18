// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using HyperPresentation.Controls.Icons;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that one icon is baked from its source in the format of its end point, or refused with the reason.</summary>
public sealed class IconBakerTests
{
    /// <summary>Verifies the lists of sizes the bake takes and the ones it refuses with a reason.</summary>
    /// <param name="text">The sizes as the layout reader writes them.</param>
    /// <param name="valid">Whether they are valid.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("", true)]
    [Arguments("32,16", true)]
    [Arguments("4,1024", true)]
    [Arguments("3", false)]
    [Arguments("1025", false)]
    [Arguments("16,16", false)]
    [Arguments("16,?", false)]
    [Arguments("x", false)]
    [Arguments("4,5,6,7,8,9,10,11,12,13,14,15,16,17,18,19,20,21,22,23,24,25,26,27,28,29,30,31,32,33,34,35,36", false)]
    public async Task TrySizes_AcceptsOnlyWholeSizesOnceEach(string text, bool valid)
    {
        var accepted = IconBaker.TrySizes(text, out var sizes, out var message);

        await Assert.That(accepted).IsEqualTo(valid);
        await Assert.That(message.Length == 0).IsEqualTo(valid);
        await Assert.That(sizes).IsEquivalentTo(sizes.Order().ToArray());
    }

    /// <summary>Verifies that a source with no bytes, a missing declaration, no end point and sizes that are not valid are told from each other.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Bake_RefusesWhatItCannotBake()
    {
        var declaration = new IconDeclaration("icon", "icon.svg", string.Empty, string.Empty, string.Empty, 0, 0);
        var svg = Encoding.UTF8.GetBytes(IconSamples.Svg(IconSamples.Red));

        await Assert.That(IconBaker.Bake(default, declaration, BakeTarget.Vulkan, CancellationToken.None).Status).IsEqualTo(BakeStatus.Empty);
        await Assert.That(IconBaker.Bake(svg, declaration, BakeTarget.None, CancellationToken.None).Status).IsEqualTo(BakeStatus.Refused);
        await Assert.That(IconBaker.Bake(svg, declaration with { Sizes = "2" }, BakeTarget.Vulkan, CancellationToken.None).Status).IsEqualTo(BakeStatus.Refused);
        await Assert.That(() => IconBaker.Bake(svg, null!, BakeTarget.Vulkan, CancellationToken.None)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that a vector that uses the colour of the text is a mask when it says so and refused when it says it is not, and a picture is a mask only when it says so.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Bake_ChoosesBetweenMasksAndPictures()
    {
        var current = Encoding.UTF8.GetBytes(IconSamples.Svg("currentColor"));
        var plain = Encoding.UTF8.GetBytes(IconSamples.Svg(IconSamples.Red));
        var declaration = new IconDeclaration("icon", "icon.svg", string.Empty, string.Empty, IconSamples.Sizes[1..^1], 0, 0);

        var automatic = IconBaker.Bake(current, declaration, BakeTarget.Vulkan, CancellationToken.None);
        var untinted = IconBaker.Bake(plain, declaration with { Tint = "false" }, BakeTarget.Vulkan, CancellationToken.None);
        var refused = IconBaker.Bake(current, declaration with { Tint = "false" }, BakeTarget.Vulkan, CancellationToken.None);
        var forced = IconBaker.Bake(plain, declaration with { Kind = "svg" }, BakeTarget.Vulkan, CancellationToken.None);
        var bitmap = IconBaker.Bake(plain, declaration with { Kind = "bitmap" }, BakeTarget.Vulkan, CancellationToken.None);

        await Assert.That(IsMask(automatic, BakeTarget.Vulkan)).IsTrue();
        await Assert.That(IsMask(untinted, BakeTarget.Vulkan)).IsFalse();
        await Assert.That(refused.Status).IsEqualTo(BakeStatus.Refused);
        await Assert.That(IsMask(forced, BakeTarget.Vulkan)).IsTrue();
        await Assert.That(bitmap.Status).IsEqualTo(BakeStatus.Undecodable);
    }

    /// <summary>Verifies that a picture is baked, as a picture or a mask, and that its identity is the same for the same pixels.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Bake_APicture_IsBakedAtEachSize()
    {
        var png = await IconSamples.PngAsync();
        var declaration = new IconDeclaration("icon", "icon.png", string.Empty, string.Empty, IconSamples.Sizes[1..^1], 0, 0);

        var picture = IconBaker.Bake(png, declaration, BakeTarget.Direct3D12, CancellationToken.None);
        var again = IconBaker.Bake(png, declaration, BakeTarget.Direct3D12, CancellationToken.None);
        var mask = IconBaker.Bake(png, declaration with { Tint = "true" }, BakeTarget.Direct3D12, CancellationToken.None);

        await Assert.That(IsMask(picture, BakeTarget.Direct3D12)).IsFalse();
        await Assert.That(IsMask(mask, BakeTarget.Direct3D12)).IsTrue();
        await Assert.That(again.Bytes).IsEquivalentTo(picture.Bytes);
        await Assert.That(mask.Bytes).IsNotEquivalentTo(picture.Bytes);
    }

    /// <summary>Verifies that a bake that is cancelled is not reported as a fault of the source.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Bake_WhenCancelled_Throws()
    {
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();
        var png = await IconSamples.PngAsync();
        var declaration = new IconDeclaration("icon", "icon.png", string.Empty, string.Empty, string.Empty, 0, 0);

        await Assert.That(() => IconBaker.Bake(png, declaration, BakeTarget.Vulkan, cancelled.Token)).Throws<OperationCanceledException>();
    }

    /// <summary>Tells whether a baked icon is a mask.</summary>
    /// <param name="result">The bake's result.</param>
    /// <param name="target">The end point it was baked for.</param>
    /// <returns><see langword="true"/> for a mask.</returns>
    private static bool IsMask(BakeResult result, BakeTarget target) => BakedLayout.Check(result.Bytes, target, out var header) is null && header.IsMask;
}
