// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Icons;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that the build's bake names its files by rule and, for any layouts it is given, writes one manifest for each layout that declares icons and nothing else.</summary>
public sealed class IconBakeRunFuzzTests
{
    /// <summary>The ending of the name of a baked icon's file.</summary>
    private const string BlobEnding = ".hpic";

    /// <summary>The most layouts a run is given.</summary>
    private const int MostLayouts = 3;

    /// <summary>The most characters of a generated name.</summary>
    private const int MostName = 12;

    /// <summary>The kinds of layout a run is given: one that declares an icon, one that declares none, one that is not JSON, and one that is not there.</summary>
    private enum LayoutKind
    {
        /// <summary>A layout with a declared icon whose file is not there.</summary>
        Declares = 0,

        /// <summary>A layout that declares no icon.</summary>
        Plain = 1,

        /// <summary>Text that is not a layout.</summary>
        NotJson = 2,

        /// <summary>A path with no file.</summary>
        Absent = 3,
    }

    /// <summary>Gets the characters of an identity.</summary>
    private static Gen<char> Digits { get; } = Gen.Char["0123456789abcdef"];

    /// <summary>Gets the characters of a name.</summary>
    private static Gen<char> Letters { get; } = Gen.Char["abc"];

    /// <summary>Fuzzes the name of a baked icon's file: it is the folder, then the identity, then the ending, and no identity gives the name of another.</summary>
    [Test]
    [Category("Fuzz")]
    public void BlobPath_AnyIdentityAndFolder_IsTheFolderWithTheIdentityAndTheEnding() =>
        Gen.Select(Gen.String[Digits, 1, MostName], Gen.String[Digits, 1, MostName], Gen.String[Letters, 1, MostName]).Sample(
            static (id, otherId, folder) =>
            {
                var path = IconBakeRun.BlobPath(id, folder);
                var other = IconBakeRun.BlobPath(otherId, folder);
                if (path != Path.Combine(folder, id + BlobEnding) || Path.GetDirectoryName(path) != folder || (path == other) != (id == otherId))
                {
                    throw new InvalidOperationException($"\"{path}\" is not the file of {id} in {folder}.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes the name of a manifest: it is in the folder, starts with the layout's file name and ends as manifests do, and layouts in different folders get different names.</summary>
    [Test]
    [Category("Fuzz")]
    public void ManifestPath_AnyLayouts_KeepsLayoutsOfOneNameApart() =>
        Gen.Select(Gen.String[Letters, 1, MostName], Gen.String[Letters, 1, MostName], Gen.String[Letters, 1, MostName]).Sample(
            static (name, folder, otherFolder) =>
            {
                var layout = $"/{folder}/{name}.ui.json";
                var other = $"/{otherFolder}/{name}.ui.json";
                var path = IconBakeRun.ManifestPath(layout, "out");
                var otherPath = IconBakeRun.ManifestPath(other, "out");
                if (Path.GetDirectoryName(path) != "out" || !Path.GetFileName(path).StartsWith($"{name}.ui.json.", StringComparison.Ordinal)
                    || !path.EndsWith(BakeManifest.Extension, StringComparison.Ordinal) || path != IconBakeRun.ManifestPath(layout, "out") || (path == otherPath) != (folder == otherFolder))
                {
                    throw new InvalidOperationException($"\"{path}\" is not the manifest of {layout}.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes the end point: a name that is no end point is refused with the documented exception and nothing is written, and any other name is accepted.</summary>
    [Test]
    [Category("Fuzz")]
    public void Run_AnyEndPoint_IsRefusedWithAnArgumentExceptionOrBakes() =>
        Gen.String[0, MostName].Sample(
            static endPoint =>
            {
                using var folder = new IconFolder();
                var isEndPoint = EndPoints.TargetOf(endPoint) != BakeTarget.None;
                try
                {
                    var written = IconBakeRun.Run([], endPoint, folder.Manifests, CancellationToken.None);
                    if (!isEndPoint || written.Length != 0)
                    {
                        throw new InvalidOperationException($"\"{endPoint}\" baked.");
                    }
                }
                catch (ArgumentException) when (!isEndPoint)
                {
                    if (Directory.Exists(folder.Manifests))
                    {
                        throw new InvalidOperationException($"\"{endPoint}\" was refused after a folder was made.");
                    }
                }
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

    /// <summary>Verifies the arguments that are never allowed: no layouts, and no folder, are refused with the exceptions the documentation names.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Run_NoLayoutsOrNoFolder_IsRefused()
    {
        await Assert.That(static () => IconBakeRun.Run(null!, EndPoints.Linux, "out", CancellationToken.None)).Throws<ArgumentNullException>();
        await Assert.That(static () => IconBakeRun.Run([], EndPoints.Linux, string.Empty, CancellationToken.None)).Throws<ArgumentException>();
        await Assert.That(static () => IconBakeRun.Run([], EndPoints.Linux, null!, CancellationToken.None)).Throws<ArgumentNullException>();
    }

    /// <summary>Fuzzes a run: for any layouts, one manifest is written for each that declares an icon, in order, and nothing is written for the others, so a run again changes nothing.</summary>
    [Test]
    [Category("Fuzz")]
    public void Run_AnyLayouts_WritesOneManifestForEachThatDeclaresIcons() =>
        Gen.Select(Gen.Enum<LayoutKind>().Array[0, MostLayouts], Gen.Enum<BakeTarget>().Where(static target => target != BakeTarget.None)).Sample(
            static (kinds, target) =>
            {
                using var folder = new IconFolder();
                var paths = new string[kinds.Length];
                for (var i = 0; i < kinds.Length; i++)
                {
                    paths[i] = folder.Combine($"L{i}.ui.json");
                    WriteLayout(folder, paths[i], i, kinds[i]);
                }

                var endPoint = EndPoints.NameOf(target);
                var written = IconBakeRun.Run(paths, endPoint, folder.Manifests, CancellationToken.None);
                var expected = paths.Where((_, index) => kinds[index] == LayoutKind.Declares).Select(path => IconBakeRun.ManifestPath(path, folder.Manifests)).ToArray();
                var before = written.Select(File.GetLastWriteTimeUtc).ToArray();
                var again = IconBakeRun.Run(paths, endPoint, folder.Manifests, CancellationToken.None);
                if (!written.SequenceEqual(expected) || !Array.TrueForAll(written, File.Exists) || !again.SequenceEqual(written)
                    || !again.Select(File.GetLastWriteTimeUtc).SequenceEqual(before))
                {
                    throw new InvalidOperationException("The manifests are not one for each layout that declares an icon, or a run again rewrote them.");
                }
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

    /// <summary>Fuzzes a cancelled run: any layouts and an already cancelled token give the documented exception, unless there was nothing to bake.</summary>
    [Test]
    [Category("Fuzz")]
    public void Run_WhenCancelled_ThrowsForAnyLayouts() =>
        Gen.Int[1, MostLayouts].Sample(
            static count =>
            {
                using var folder = new IconFolder();
                var paths = Enumerable.Range(0, count).Select(index => folder.Write($"L{index}.ui.json", "{}")).ToArray();
                using var source = new CancellationTokenSource();
                source.Cancel();
                try
                {
                    _ = IconBakeRun.Run(paths, EndPoints.Linux, folder.Manifests, source.Token);
                }
                catch (OperationCanceledException)
                {
                    return;
                }

                throw new InvalidOperationException("A cancelled run went on.");
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

    /// <summary>Writes a layout of a kind.</summary>
    /// <param name="folder">The folder.</param>
    /// <param name="path">The layout's path.</param>
    /// <param name="index">The layout's place in the run, which makes its class its own.</param>
    /// <param name="kind">The kind.</param>
    private static void WriteLayout(IconFolder folder, string path, int index, LayoutKind kind)
    {
        var text = kind switch
        {
            LayoutKind.Declares => IconSamples.Hub($"Sample.View{index}", IconSamples.Mark, $"absent{index}.svg", string.Empty),
            LayoutKind.Plain => """{ "class": "Sample.Plain", "root": { "type": "Column" } }""",
            LayoutKind.NotJson => "not a layout",
            _ => null,
        };
        if (text is not null)
        {
            _ = folder.Write(Path.GetFileName(path), text);
        }
    }
}
