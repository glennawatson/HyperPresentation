// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;

namespace HyperPresentation.Benchmarks;

/// <summary>
/// Measures a call from the program into the page, with nothing done on the other side. Every frame, event and sound a browser
/// window handles crosses this way, so this is the floor under all of them.
/// </summary>
public class PageCallBenchmarks
{
    /// <summary>A text of the length of a short label.</summary>
    private const string Label = "Reading comfort!";

    /// <summary>The bytes handed to the page.</summary>
    private byte[] _bytes = [];

    /// <summary>Gets or sets how many bytes a view of memory holds: a few vertices, a tile's pixels, and a large frame's.</summary>
    [Params(64, 1_048_576, 8_294_400)]
    public int Bytes { get; set; }

    /// <summary>Makes the bytes.</summary>
    [GlobalSetup]
    public void Setup() => _bytes = new byte[Bytes];

    /// <summary>A call with no arguments and no result.</summary>
    [Benchmark]
    public void EmptyCall() => PageMethods.Nothing();

    /// <summary>A call with a number each way.</summary>
    /// <returns>The number.</returns>
    [Benchmark]
    public double NumberCall() => PageMethods.Echo(Bytes);

    /// <summary>A call that hands the page a short string, which is copied into the page's own.</summary>
    /// <returns>The length.</returns>
    [Benchmark]
    public int StringCall() => PageMethods.LengthOf(Label);

    /// <summary>A call that hands the page a view of the program's memory, with nothing copied.</summary>
    /// <returns>The bytes in the view.</returns>
    [Benchmark]
    public int ViewCall() => PageMethods.ViewLength(_bytes);

    /// <summary>A call that hands the page a view of the program's memory, which the page copies.</summary>
    /// <returns>The bytes copied.</returns>
    [Benchmark]
    public int ViewCopiedCall() => PageMethods.ViewCopy(_bytes);
}
