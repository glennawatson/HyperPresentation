// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Icons;
using HyperPresentation.Rendering.Cpu;

namespace HyperPresentation.Benchmarks;

/// <summary>
/// Measures writing one baked size into a surface's pixels, a mask tinted or a picture copied, in each row layout. Every backend does this
/// before it uploads, so it is measured apart from the uploads.
/// </summary>
public class IconWriteBenchmarks
{
    /// <summary>The colour a mask is drawn in.</summary>
    private const uint Ink = 0xFF3366CC;

    /// <summary>The set that holds the icon.</summary>
    private IconSet _set = null!;

    /// <summary>The surface written to.</summary>
    private IRenderSurface _surface = null!;

    /// <summary>What the surface shows.</summary>
    private IconKey _key;

    /// <summary>Gets or sets the baked format.</summary>
    [Params(BakeTarget.Vulkan, BakeTarget.Direct3D12, BakeTarget.Metal)]
    public BakeTarget Format { get; set; }

    /// <summary>Gets or sets the side written.</summary>
    [ParamsSource(nameof(Sizes))]
    public int Size { get; set; }

    /// <summary>Gets or sets the kind of source.</summary>
    [Params(IconContent.SvgMask, IconContent.SvgPicture)]
    public IconContent Content { get; set; }

    /// <summary>Gets the usual sizes.</summary>
    /// <returns>The sizes.</returns>
    public static IEnumerable<int> Sizes() => IconBaker.DefaultSizes();

    /// <summary>Bakes and loads the icon and makes the surface.</summary>
    /// <returns>A task that completes when they are ready.</returns>
    /// <exception cref="InvalidOperationException">The icon was not loaded.</exception>
    [GlobalSetup]
    public async Task SetupAsync()
    {
        var source = await IconSource.CreateAsync(Content).ConfigureAwait(false);
        var baked = IconBaker.Bake(source.Bytes, source.Declaration, Format, CancellationToken.None).Bytes;
        _set = new(Format);
        _ = _set.Open(new("Benchmarks.Screen", Format, ["icon"], _ => baked));
        if (!_set.TryGet("icon", out var image))
        {
            throw new InvalidOperationException("The icon was not loaded.");
        }

        _key = new(image, Size, image.ColorFor(Ink));
        _surface = new CpuSurfaceFactory().Create(Size, Size);
    }

    /// <summary>Releases the surface and the set.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _surface.Dispose();
        _set.Dispose();
    }

    /// <summary>Writes the size into the surface's pixels.</summary>
    /// <returns>Whether it was written.</returns>
    [Benchmark]
    public bool Write() => _surface.Write(in _key, static (target, in key) => IconRaster.Write(target, in key));
}
