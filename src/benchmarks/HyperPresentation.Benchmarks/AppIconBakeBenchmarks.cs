// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using HyperPresentation.Icons;

namespace HyperPresentation.Benchmarks;

/// <summary>Measures the build's writing of each system's icon files from one source.</summary>
public class AppIconBakeBenchmarks
{
    /// <summary>The art written.</summary>
    private AppIconArt _art = null!;

    /// <summary>Gets or sets the kind of source.</summary>
    [Params(IconContent.SvgPicture, IconContent.PngPicture)]
    public IconContent Content { get; set; }

    /// <summary>Reads the source.</summary>
    /// <returns>A task that completes when the source is ready.</returns>
    [GlobalSetup]
    public async Task SetupAsync()
    {
        var source = await IconSource.CreateAsync(Content).ConfigureAwait(false);
        _art = AppIconArt.Read(source.Bytes, CancellationToken.None);
    }

    /// <summary>Writes the Windows icon file.</summary>
    /// <returns>The file.</returns>
    [Benchmark]
    public byte[] Ico() => IcoFile.Write(_art, CancellationToken.None);

    /// <summary>Writes the macOS icon file.</summary>
    /// <returns>The file.</returns>
    [Benchmark]
    public byte[] Icns() => IcnsFile.Write(_art, CancellationToken.None);

    /// <summary>Writes the Linux theme's icons.</summary>
    /// <returns>The files.</returns>
    [Benchmark]
    public IconThemeFile[] Hicolor() => HicolorIcons.Files(_art, "org.example.app", CancellationToken.None);

    /// <summary>Writes the pixels of the Linux window icon.</summary>
    /// <returns>The data.</returns>
    [Benchmark]
    public byte[] WindowIcon() => WindowIconFile.Write(_art, CancellationToken.None);
}
