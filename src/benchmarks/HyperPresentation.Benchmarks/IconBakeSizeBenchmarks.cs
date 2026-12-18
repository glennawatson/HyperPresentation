// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using BenchmarkDotNet.Attributes;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Icons;

namespace HyperPresentation.Benchmarks;

/// <summary>Measures baking one icon at one size, for every size the controls draw and every kind of source. The row layout barely changes this cost, so it is baked packed.</summary>
public class IconBakeSizeBenchmarks
{
    /// <summary>The source being baked.</summary>
    private IconSource _source = null!;

    /// <summary>Gets or sets the side baked.</summary>
    [ParamsSource(nameof(Sizes))]
    public int Size { get; set; }

    /// <summary>Gets or sets the kind of source.</summary>
    [Params(IconContent.SvgMask, IconContent.SvgPicture, IconContent.PngPicture)]
    public IconContent Content { get; set; }

    /// <summary>Gets the usual sizes.</summary>
    /// <returns>The sizes.</returns>
    public static IEnumerable<int> Sizes() => IconBaker.DefaultSizes();

    /// <summary>Makes the source and declares the one size.</summary>
    /// <returns>A task that completes when the source is ready.</returns>
    [GlobalSetup]
    public async Task SetupAsync()
    {
        var source = await IconSource.CreateAsync(Content).ConfigureAwait(false);
        _source = source with { Declaration = source.Declaration with { Sizes = Size.ToString(CultureInfo.InvariantCulture) } };
    }

    /// <summary>Bakes the icon.</summary>
    /// <returns>The result.</returns>
    [Benchmark]
    public BakeResult Bake() => IconBaker.Bake(_source.Bytes, _source.Declaration, BakeTarget.Vulkan, CancellationToken.None);
}
