// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Icons;

namespace HyperPresentation.Benchmarks;

/// <summary>Measures baking one icon at all the usual sizes, as a build does, in each row layout, and loading the result into an icon set.</summary>
public class IconBakeFormatBenchmarks
{
    /// <summary>The identity of the file the benchmark assembly embeds.</summary>
    private static readonly string[] Embedded = ["0123456789abcdef"];

    /// <summary>The source being baked.</summary>
    private IconSource _source = null!;

    /// <summary>The baked icon's screen.</summary>
    private BakedScreen _screen = null!;

    /// <summary>The set the screen is opened in.</summary>
    private IconSet _set = null!;

    /// <summary>Gets or sets the baked format.</summary>
    [Params(BakeTarget.Vulkan, BakeTarget.Direct3D12, BakeTarget.Metal)]
    public BakeTarget Format { get; set; }

    /// <summary>Gets or sets the kind of source.</summary>
    [Params(IconContent.SvgMask, IconContent.SvgPicture, IconContent.PngPicture)]
    public IconContent Content { get; set; }

    /// <summary>Makes the source, bakes it once and makes the set.</summary>
    /// <returns>A task that completes when they are ready.</returns>
    [GlobalSetup]
    public async Task SetupAsync()
    {
        _source = await IconSource.CreateAsync(Content).ConfigureAwait(false);
        var baked = Bake().Bytes;
        _screen = new("Benchmarks.Screen", Format, ["icon"], _ => baked);
        _set = new(Format);
    }

    /// <summary>Releases the set.</summary>
    [GlobalCleanup]
    public void Cleanup() => _set.Dispose();

    /// <summary>Bakes every usual size.</summary>
    /// <returns>The result.</returns>
    [Benchmark]
    public BakeResult Bake() => IconBaker.Bake(_source.Bytes, _source.Declaration, Format, CancellationToken.None);

    /// <summary>Loads the baked icon by opening its screen, which checks it and reads its table of sizes, and lets it go.</summary>
    [Benchmark]
    public void OpenAndLeave() => _set.Open(_screen).Dispose();

    /// <summary>Opens a resource of the assembly, as a screen's generated code does before it is opened.</summary>
    /// <returns>The source.</returns>
    [Benchmark]
    public BakedSource OpenResource() => BakedResources.Source(typeof(IconBakeFormatBenchmarks).Assembly, Embedded);
}
