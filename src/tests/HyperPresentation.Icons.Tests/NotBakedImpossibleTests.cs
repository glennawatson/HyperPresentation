// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Icons;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that an icon that is not baked cannot be loaded: a default build never calls the run time loading, and the loader accepts exactly what the build writes.</summary>
public sealed class NotBakedImpossibleTests
{
    /// <summary>Verifies that a project built with the defaults gets baked registrations that never call the run time loading, whichever end point it is.</summary>
    /// <param name="target">The end point's format.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(BakeTarget.Vulkan)]
    [Arguments(BakeTarget.Direct3D12)]
    [Arguments(BakeTarget.Metal)]
    public async Task DefaultBuild_NeverCallsTheRuntimeLoading(BakeTarget target)
    {
        using var folder = new IconFolder();
        folder.WriteHub(EndPoints.NameOf(target));

        var run = folder.Generate(target);

        await Assert.That(run.ScreenSource).IsNotEmpty();
        await Assert.That(run.AllSource).DoesNotContain("RuntimeIcon");
    }

    /// <summary>Verifies that a picture or a document is refused where an icon is loaded, so a source is never taken for a baked icon.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Loader_RefusesSources()
    {
        var png = await IconSamples.PngAsync();
        var svg = System.Text.Encoding.UTF8.GetBytes(IconSamples.Svg(IconSamples.Red));

        await Assert.That(() => IconImage.Open("a picture", BakeTarget.Vulkan, _ => png, 0)).Throws<InvalidDataException>();
        await Assert.That(() => IconImage.Open("a document", BakeTarget.Vulkan, _ => svg, 0)).Throws<InvalidDataException>();
    }

    /// <summary>Verifies that every icon the build bakes, from a vector or a picture, as a mask or not, for each end point, is what that end point's loader accepts and no other's.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BakedIcons_AreExactlyWhatTheLoaderAccepts()
    {
        var png = await IconSamples.PngAsync();
        var svg = System.Text.Encoding.UTF8.GetBytes(IconSamples.Svg(IconSamples.Red));
        var sources = new[] { Declare(svg, string.Empty), Declare(svg, "false"), Declare(png, string.Empty), Declare(png, "true") };
        foreach (var target in new[] { BakeTarget.Vulkan, BakeTarget.Direct3D12, BakeTarget.Metal })
        {
            foreach (var source in sources)
            {
                var baked = IconBaker.Bake(source.Bytes, source.Declaration, target, CancellationToken.None);
                var opened = IconImage.Open("a baked icon", target, _ => baked.Bytes, 0);

                await Assert.That(baked.Status).IsEqualTo(BakeStatus.Baked);
                await Assert.That(BakedLayout.Check(baked.Bytes, target, out var header)).IsNull();
                await Assert.That(header.Target).IsEqualTo(target);
                await Assert.That(opened.Levels.Length).IsEqualTo(1 + 1);
                foreach (var other in new[] { BakeTarget.Vulkan, BakeTarget.Direct3D12, BakeTarget.Metal }.Where(other => other != target))
                {
                    await Assert.That(BakedLayout.Check(baked.Bytes, other, out _)).IsNotNull();
                }
            }
        }
    }

    /// <summary>Makes a source and its declaration.</summary>
    /// <param name="bytes">The source's bytes.</param>
    /// <param name="tint">The tint member, or empty for none.</param>
    /// <returns>The pair.</returns>
    private static Source Declare(byte[] bytes, string tint) => new(bytes, new("icon", "icon", string.Empty, tint, IconSamples.Sizes[1..^1], 0, 0));

    /// <summary>A source and what its layout declares for it.</summary>
    /// <param name="Bytes">The source's bytes.</param>
    /// <param name="Declaration">The declaration.</param>
    private sealed record Source(byte[] Bytes, IconDeclaration Declaration);
}
