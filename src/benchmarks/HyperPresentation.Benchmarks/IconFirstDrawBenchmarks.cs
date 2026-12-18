// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Icons;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Benchmarks;

/// <summary>
/// Measures each backend's loading of one baked size: the first frame that shows it makes the surface, uploads it and lets it go, against a
/// frame that draws the surface the cache already holds. Each benchmark project supplies its backends.
/// </summary>
public class IconFirstDrawBenchmarks
{
    /// <summary>The colour a mask is drawn in.</summary>
    private const uint Ink = 0xFF3366CC;

    /// <summary>The colour under the icon, whose lowest bit alternates so a backend never repeats a frame without drawing it.</summary>
    private const uint Paper = 0xFF303030;

    /// <summary>The backend drawn through.</summary>
    private IRenderBackend _backend = null!;

    /// <summary>The cache whose surface each first draw makes and lets go.</summary>
    private ShapeCache _cold = null!;

    /// <summary>The cache whose surface stays.</summary>
    private ShapeCache _warm = null!;

    /// <summary>The set that holds the icon.</summary>
    private IconSet _set = null!;

    /// <summary>What the surface shows.</summary>
    private IconKey _key;

    /// <summary>The number of frames drawn.</summary>
    private uint _frames;

    /// <summary>Gets or sets the backend.</summary>
    [ParamsSource(nameof(Backends))]
    public BakeTarget Backend { get; set; }

    /// <summary>Gets or sets the side drawn.</summary>
    [ParamsSource(nameof(Sizes))]
    public int Size { get; set; }

    /// <summary>Gets or sets the kind of source.</summary>
    [Params(IconContent.SvgMask, IconContent.SvgPicture)]
    public IconContent Content { get; set; }

    /// <summary>Gets the backends this project measures.</summary>
    /// <returns>The backends.</returns>
    public static IEnumerable<BakeTarget> Backends() =>
        FirstDrawBackends.All();

    /// <summary>Gets the usual sizes.</summary>
    /// <returns>The sizes.</returns>
    public static IEnumerable<int> Sizes() => IconBaker.DefaultSizes();

    /// <summary>Makes the backend, bakes and loads the icon and warms the kept surface.</summary>
    /// <returns>A task that completes when they are ready.</returns>
    /// <exception cref="InvalidOperationException">The icon was not loaded, or a backend could not be made.</exception>
    [GlobalSetup]
    public async Task SetupAsync()
    {
        var source = await IconSource.CreateAsync(Content).ConfigureAwait(false);
        _backend = FirstDrawBackends.Create(Backend);
        _backend.Resize(new(Size, Size));
        var baked = IconBaker.Bake(source.Bytes, source.Declaration, Backend, CancellationToken.None).Bytes;
        _cold = new(_backend.Surfaces);
        _warm = new(_backend.Surfaces);
        _set = new(Backend);
        _ = _set.Open(new("Benchmarks.Screen", Backend, ["icon"], _ => baked));
        if (!_set.TryGet("icon", out var image))
        {
            throw new InvalidOperationException("The icon was not loaded.");
        }

        _key = new(image, Size, image.ColorFor(Ink));
        CachedDraw();
    }

    /// <summary>Releases everything.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _set.Dispose();
        _cold.Dispose();
        _warm.Dispose();
        _backend.Dispose();
    }

    /// <summary>Draws a frame from the surface the cache already holds.</summary>
    [Benchmark(Baseline = true)]
    public void CachedDraw() => Draw(_warm);

    /// <summary>Makes the surface, draws the first frame with it and lets it go.</summary>
    [Benchmark]
    public void FirstDraw()
    {
        Draw(_cold);
        _ = _cold.EvictIcon(_key.Image.Id);
    }

    /// <summary>Draws one frame of the icon from a cache.</summary>
    /// <param name="shapes">The cache.</param>
    private void Draw(ShapeCache shapes)
    {
        var surface = shapes.Icon(in _key);
        using var pass = _backend.BeginFrame();
        _frames++;
        pass.Clear(Paper ^ (_frames & 1));
        pass.DrawSurface(surface, new(0, 0, Size, Size), false);
    }
}
