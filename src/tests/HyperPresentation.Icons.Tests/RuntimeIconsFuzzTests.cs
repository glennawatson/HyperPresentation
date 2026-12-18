// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Icons;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that icons loaded from files while the program runs are loaded, or refused with the exception the documentation names for the first thing wrong, whatever the files are.</summary>
public sealed class RuntimeIconsFuzzTests
{
    /// <summary>The most icons a load is given.</summary>
    private const int MostIcons = 3;

    /// <summary>The name of the screen the tests load icons for.</summary>
    private const string ScreenName = "Screen";

    /// <summary>The bytes of a source no codec reads.</summary>
    private static readonly byte[] Noise = [1, 2, 1 + 2];

    /// <summary>What an icon's file is.</summary>
    private enum FileKind
    {
        /// <summary>A vector the loader reads.</summary>
        Vector = 0,

        /// <summary>A file that is not there.</summary>
        Absent = 1,

        /// <summary>No path.</summary>
        NoPath = 2,

        /// <summary>A file with no bytes.</summary>
        Empty = 3,

        /// <summary>A file of bytes no codec reads.</summary>
        Noise = 4,
    }

    /// <summary>What a load ends in.</summary>
    private enum Outcome
    {
        /// <summary>The screen is loaded.</summary>
        Loaded = 0,

        /// <summary>An argument is refused.</summary>
        Argument = 1,

        /// <summary>A file cannot be read.</summary>
        Input = 2,

        /// <summary>A source is refused.</summary>
        Data = 3,
    }

    /// <summary>Fuzzes the load: for any files, names, screen and end point the outcome is the one the first thing wrong gives, and a loaded screen has the names, in order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public Task LoadAsync_AnyFiles_LoadsOrIsRefusedAsTheDocumentationSays() =>
        Gen.Select(
            Gen.Enum<FileKind>().Array[0, MostIcons],
            Gen.OneOf("a", "b", string.Empty).Array[MostIcons],
            Gen.OneOf(ScreenName, string.Empty),
            Gen.Enum<BakeTarget>()).SampleAsync(
            static async (kinds, names, screen, target) =>
            {
                using var folder = new IconFolder();
                var files = new RuntimeIconFile[kinds.Length];
                for (var i = 0; i < files.Length; i++)
                {
                    files[i] = new(names[i], PathOf(folder, i, kinds[i]));
                }

                var expected = Expect(kinds, names, screen, target);
                var outcome = Outcome.Loaded;
                BakedScreen? loaded = null;
                try
                {
                    loaded = await RuntimeIcons.LoadAsync(screen, target, files, CancellationToken.None);
                }
                catch (ArgumentException)
                {
                    outcome = Outcome.Argument;
                }
                catch (IOException)
                {
                    outcome = Outcome.Input;
                }
                catch (InvalidDataException)
                {
                    outcome = Outcome.Data;
                }

                if (outcome != expected || (loaded is not null && (loaded.Screen != screen || loaded.Target != target || !loaded.Names.SequenceEqual(names.Take(kinds.Length)))))
                {
                    throw new InvalidOperationException($"The load ended in {outcome}, not {expected}.");
                }
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

    /// <summary>Verifies that no files, and a token that is already cancelled, are refused as the documentation says.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LoadAsync_NoFilesOrACancelledToken_IsRefused()
    {
        await Assert.That(static async () => await RuntimeIcons.LoadAsync(ScreenName, BakeTarget.Vulkan, null!, CancellationToken.None)).Throws<ArgumentNullException>();
        using var source = new CancellationTokenSource();
        await source.CancelAsync();
        using var folder = new IconFolder();
        var files = new[] { new RuntimeIconFile("a", PathOf(folder, 0, FileKind.Vector)) };

        await Assert.That(async () => await RuntimeIcons.LoadAsync(ScreenName, BakeTarget.Vulkan, files, source.Token)).Throws<OperationCanceledException>();
    }

    /// <summary>Verifies that no icons, and no screen, are refused by the load of bytes as the documentation says.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Load_NoIconsOrNoScreen_IsRefused()
    {
        await Assert.That(static () => RuntimeIcons.Load(ScreenName, BakeTarget.Vulkan, null!, CancellationToken.None)).Throws<ArgumentNullException>();
        await Assert.That(static () => RuntimeIcons.Load(string.Empty, BakeTarget.Vulkan, [], CancellationToken.None)).Throws<ArgumentException>();
        await Assert.That(static () => RuntimeIcons.Load(null!, BakeTarget.Vulkan, [], CancellationToken.None)).Throws<ArgumentNullException>();
    }

    /// <summary>Gets the path of an icon's file, writing the file when its kind has one.</summary>
    /// <param name="folder">The folder the files are in.</param>
    /// <param name="index">The icon's place in the load.</param>
    /// <param name="kind">What the file is.</param>
    /// <returns>The path.</returns>
    private static string PathOf(IconFolder folder, int index, FileKind kind)
    {
        var name = $"icon{index}.bin";
        return kind switch
        {
            FileKind.Vector => folder.Write(name, IconSamples.Svg(IconSamples.Red)),
            FileKind.Empty => folder.Write(name, []),
            FileKind.Noise => folder.Write(name, Noise),
            FileKind.NoPath => string.Empty,
            _ => folder.Combine(name),
        };
    }

    /// <summary>Works out what a load should end in, in the order the documentation gives: files are read first, then the screen and end point, then each icon.</summary>
    /// <param name="kinds">What each file is.</param>
    /// <param name="names">The icons' names.</param>
    /// <param name="screen">The screen's name.</param>
    /// <param name="target">The end point.</param>
    /// <returns>The outcome.</returns>
    private static Outcome Expect(FileKind[] kinds, string[] names, string screen, BakeTarget target)
    {
        var unreadable = Array.Find(kinds, static kind => kind is FileKind.NoPath or FileKind.Absent);
        if (unreadable != FileKind.Vector)
        {
            return unreadable == FileKind.NoPath ? Outcome.Argument : Outcome.Input;
        }

        return screen.Length == 0 || target == BakeTarget.None ? Outcome.Argument : ExpectIcons(kinds, names);
    }

    /// <summary>Works out what a load should end in once every file is read and the screen and end point are good: each icon is checked in turn.</summary>
    /// <param name="kinds">What each file is.</param>
    /// <param name="names">The icons' names.</param>
    /// <returns>The outcome.</returns>
    private static Outcome ExpectIcons(FileKind[] kinds, string[] names)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < kinds.Length; i++)
        {
            if (names[i].Length == 0 || !seen.Add(names[i]))
            {
                return Outcome.Argument;
            }

            if (kinds[i] is FileKind.Empty or FileKind.Noise)
            {
                return Outcome.Data;
            }
        }

        return Outcome.Loaded;
    }
}
