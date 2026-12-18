// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Icons;
using HyperPresentation.Platform.Linux.Wayland;

namespace HyperPresentation.Benchmarks;

/// <summary>Measures what a window does with its icon's baked pixels when it opens.</summary>
public class AppIconLoadBenchmarks
{
    /// <summary>The baked pixels.</summary>
    private byte[] _data = [];

    /// <summary>Room for the premultiplied pixels of the largest image.</summary>
    private byte[] _premultiplied = [];

    /// <summary>Bakes the pixels.</summary>
    /// <returns>A task that completes when they are ready.</returns>
    [GlobalSetup]
    public async Task SetupAsync()
    {
        var source = await IconSource.CreateAsync(IconContent.SvgPicture).ConfigureAwait(false);
        _data = WindowIconFile.Write(AppIconArt.Read(source.Bytes, CancellationToken.None), CancellationToken.None);
        _premultiplied = new byte[_data.Length];
    }

    /// <summary>Finds the images in the data.</summary>
    /// <returns>The images.</returns>
    [Benchmark]
    public WindowIconImage[] Images() => WindowIcons.Images(_data);

    /// <summary>Premultiplies every image as the Wayland window does.</summary>
    [Benchmark]
    public void Premultiply()
    {
        foreach (var image in WindowIcons.Images(_data))
        {
            WaylandToplevelIcon.Premultiply(_data.AsSpan(image.Offset, image.Size * image.Size * sizeof(uint)), _premultiplied);
        }
    }
}
