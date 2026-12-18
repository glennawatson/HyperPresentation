// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using CsCheck;
using HyperPresentation.Controls.Icons;

namespace HyperPresentation.Icons.Tests;

/// <summary>Fuzzes the bake with damaged sources: it never throws, and what it says is either a baked icon the loader accepts or an error the build reports.</summary>
public sealed class CorruptImageFuzzTests
{
    /// <summary>The most bytes of noise a source has.</summary>
    private const int MostNoise = 300;

    /// <summary>The rules a damaged source may fail the build with.</summary>
    private static readonly string[] BakeRules = ["HPI002", "HPI003", "HPI004"];

    /// <summary>Gets the declarations the fuzzers choose from: every kind and tint, with the default sizes or two small ones.</summary>
    private static Gen<IconDeclaration> Declarations { get; } = Gen.Select(
        Gen.OneOf(string.Empty, "svg", "bitmap"),
        Gen.OneOf(string.Empty, "true", "false"),
        Gen.OneOf(string.Empty, IconSamples.Sizes[1..^1], "4", "x"),
        static (kind, tint, sizes) => new IconDeclaration("icon", "icon", kind, tint, sizes, 0, 0));

    /// <summary>Verifies that any bytes baked as any declaration give a result that says what happened, and a good one is what the loader accepts.</summary>
    [Test]
    [Category("Fuzz")]
    public void Bake_AnyBytes_NeverThrows() =>
        Gen.Select(Gen.Byte.Array[0, MostNoise], Declarations, Gen.Enum<BakeTarget>()).Sample(
            static (bytes, declaration, target) => CheckResult(IconBaker.Bake(bytes, declaration, target, CancellationToken.None), target),
            iter: FuzzCounts.Iterations);

    /// <summary>Verifies that a picture, a vector and a document cut short or changed anywhere never crash the bake.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Bake_DamagedSources_NeverThrow()
    {
        var png = await IconSamples.PngAsync();
        var svg = Encoding.UTF8.GetBytes(IconSamples.Svg(IconSamples.Red));
        Gen.Select(Gen.Bool, Gen.Int[0, png.Length], Gen.Int[0, png.Length - 1], Gen.Byte).Sample(
            (picture, cut, at, value) =>
            {
                var source = picture ? png : svg;
                var bytes = source[..Math.Min(cut, source.Length)];
                if (at < bytes.Length)
                {
                    bytes[at] = value;
                }

                CheckResult(IconBaker.Bake(bytes, new("icon", "icon", string.Empty, string.Empty, IconSamples.Sizes[1..^1], 0, 0), BakeTarget.Vulkan, CancellationToken.None), BakeTarget.Vulkan);
            },
            iter: FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a damaged source in a project fails the build with an error of the bake's, and never crashes the bake or the generator.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Build_DamagedSource_FailsOrBakes()
    {
        var png = await IconSamples.PngAsync();
        var compilation = IconGeneratorRun.Compile(IconSamples.ScreenSource);
        Gen.Select(Gen.Bool, Gen.Byte.Array[0, MostNoise], Gen.Int[0, png.Length], Gen.Byte).Sample(
            (cutPicture, noise, cut, value) =>
            {
                var bytes = cutPicture ? png[..cut] : noise;
                if (bytes.Length > 0)
                {
                    bytes[0] = value;
                }

                using var folder = new IconFolder();
                _ = folder.Write(IconSamples.MarkFile, bytes);
                _ = folder.Write(IconFolder.HubLayout, IconSamples.Hub(IconSamples.Mark, IconSamples.MarkFile, string.Empty));
                _ = folder.Bake(IconSamples.Linux);
                var run = IconGeneratorRun.Run(BakeTarget.Vulkan, folder.Files(), compilation);
                if (run.Ids.Length == 0 ? run.ScreenSource.Length == 0 : Array.Exists(run.Ids, static id => !Array.Exists(BakeRules, rule => rule == id)))
                {
                    throw new InvalidOperationException($"The build said {string.Join(",", run.Ids)} for a damaged source.");
                }
            },
            iter: FuzzCounts.CostlyIterations);
    }

    /// <summary>Checks a result of the bake.</summary>
    /// <param name="result">The result.</param>
    /// <param name="target">The end point it was baked for.</param>
    /// <exception cref="InvalidOperationException">The result is not what the bake promises.</exception>
    private static void CheckResult(BakeResult result, BakeTarget target)
    {
        if (result.Status == BakeStatus.Baked ? BakedLayout.Check(result.Bytes, target, out _) is not null : result.Message.Length == 0 || result.Bytes.Length != 0)
        {
            throw new InvalidOperationException($"The bake gave {result.Status} that is not what it promises.");
        }
    }
}
