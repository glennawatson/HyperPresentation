// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Icons;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;

namespace HyperPresentation.Icons.Tests;

/// <summary>Bakes icons and loads them as a running program does: from embedded resources, and through the CPU render backend.</summary>
public sealed class BakedIconLoadTests
{
    /// <summary>The number of icons the sample layout declares.</summary>
    private const int Declared = 2;

    /// <summary>The number of usual sizes of the three kinds of icon.</summary>
    private static readonly int SizesOfEachKind = IconBaker.DefaultSizes().Length;

    /// <summary>
    /// Verifies that every size of each kind of icon reaches the frame exactly as baked, in each row layout. The Metal row runs its padded
    /// rows through the CPU backend, which checks the bytes and not Metal's own upload.
    /// </summary>
    /// <param name="target">The baked format.</param>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(BakeTarget.Cpu)]
    [Arguments(BakeTarget.Vulkan)]
    [Arguments(BakeTarget.Direct3D11)]
    [Arguments(BakeTarget.Direct3D12)]
    [Arguments(BakeTarget.Metal)]
    public async Task CpuBackend_DrawsEveryBakedSizeExactly(BakeTarget target, CancellationToken cancellationToken)
    {
        var side = IconBaker.DefaultSizes()[^1];
        using var cpu = new CpuRenderBackend(static (_, _, _) => { });
        cpu.Resize(new(side, side));
        GpuBackendUnderTest under = new(
            cpu,
            destination => ReadFrame(cpu, destination),
            () => cpu.Size);

        var result = await BakedIconLoadChecks.RunAsync(under, target, cancellationToken);

        await Assert.That(result.Wrong).IsEmpty();
        await Assert.That(result.SizesDrawn).IsEqualTo(SizesOfEachKind + SizesOfEachKind + SizesOfEachKind);
    }

    /// <summary>
    /// Verifies that the icons the build's targets baked and embedded in this assembly load from its resources, and hold the bytes a bake of
    /// the same layout writes.
    /// </summary>
    /// <param name="endPoint">The end point's name.</param>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Linux")]
    [Arguments("Windows")]
    [Arguments("MacOS")]
    public async Task EmbeddedResources_LoadWhatTheBuildEmbedded(string endPoint, CancellationToken cancellationToken)
    {
        using var folder = new IconFolder();
        var layout = Path.Combine(AppContext.BaseDirectory, "Resources", "Loading.ui.json");
        var output = folder.Combine("baked");
        _ = IconBakeRun.Run([layout], endPoint, output, cancellationToken);
        var files = Directory.GetFiles(output, "*.hpic");
        var ids = Array.ConvertAll<string, string>(files, Path.GetFileNameWithoutExtension!);
        var target = EndPoints.TargetOf(endPoint);

        var source = BakedResources.Source(typeof(BakedIconLoadTests).Assembly, ids);
        using var set = new IconSet(target);
        using var lease = set.Open(new(IconSamples.Screen, target, ids, source));

        await Assert.That(files.Length).IsEqualTo(Declared);
        for (var i = 0; i < files.Length; i++)
        {
            var written = await File.ReadAllBytesAsync(files[i], cancellationToken);
            await Assert.That(source(i).SequenceEqual(written)).IsTrue();
            await Assert.That(set.TryGet(ids[i], out var image)).IsTrue();
            await Assert.That(image!.Levels.Length).IsEqualTo(SizesOfEachKind);
        }
    }

    /// <summary>Copies the CPU backend's last frame.</summary>
    /// <param name="cpu">The backend.</param>
    /// <param name="destination">Where the pixels go.</param>
    private static void ReadFrame(CpuRenderBackend cpu, Span<byte> destination) => cpu.FramePixels.CopyTo(destination);
}
