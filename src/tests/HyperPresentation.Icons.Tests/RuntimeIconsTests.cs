// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using CsCheck;
using HyperPresentation.Controls.Icons;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks the opt-in way to load icons while the program runs: it converts like the build's bake, refuses what the bake refuses, and leaves nothing behind when its screen goes.</summary>
public sealed class RuntimeIconsTests
{
    /// <summary>The most bytes of noise a source has.</summary>
    private const int MostNoise = 200;

    /// <summary>The name of the icon the tests load.</summary>
    private const string Name = "art";

    /// <summary>The screen the tests load icons for.</summary>
    private const string ScreenName = "Runtime.View";

    /// <summary>The name of the vector icon.</summary>
    private const string VectorName = "vector";

    /// <summary>The name of the picture icon.</summary>
    private const string PictureName = "picture";

    /// <summary>The sizes the tests ask for.</summary>
    private const string TwoSizes = "16, 24";

    /// <summary>A tint that makes an icon keep its own colours.</summary>
    private const string Untinted = "false";

    /// <summary>A source made of a few bytes that no codec reads.</summary>
    private static readonly byte[] Noise = [1, 2, 1 + 2];

    /// <summary>The vector the tests load.</summary>
    private static readonly byte[] Vector = Encoding.UTF8.GetBytes(IconSamples.Svg(IconSamples.Red));

    /// <summary>A vector that follows the colour of the control that shows it.</summary>
    private static readonly byte[] FollowsColor = Encoding.UTF8.GetBytes(IconSamples.Svg("currentColor"));

    /// <summary>Gets the sizes the fuzzers ask for: none, two usual ones, one that is too small and one that is not a number.</summary>
    private static Gen<string> Sizes { get; } = Gen.OneOf(string.Empty, TwoSizes, "x", "4");

    /// <summary>Verifies that a vector loaded at run time is a mask the end point's loader accepts, and a picture is not a mask.</summary>
    /// <param name="target">The end point's format.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(BakeTarget.Vulkan)]
    [Arguments(BakeTarget.Direct3D12)]
    [Arguments(BakeTarget.Metal)]
    public async Task Load_VectorsAndPictures_AreWhatTheLoaderAccepts(BakeTarget target)
    {
        var png = await IconSamples.PngAsync();

        var screen = RuntimeIcons.Load(ScreenName, target, [new(VectorName, Vector), new(PictureName, png)], CancellationToken.None);
        using var set = new IconSet(target);
        using var lease = set.Open(screen);
        _ = set.TryGet(VectorName, out var vector);
        _ = set.TryGet(PictureName, out var picture);

        await Assert.That(screen.Screen).IsEqualTo(ScreenName);
        await Assert.That(screen.Target).IsEqualTo(target);
        await Assert.That(screen.Names).IsEquivalentTo([VectorName, PictureName]);
        await Assert.That(vector!.IsMask).IsTrue();
        await Assert.That(picture!.IsMask).IsFalse();
    }

    /// <summary>Verifies that what is loaded at run time is byte for byte what the build's bake makes of the same source.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Load_IsTheBakeOfTheBuild()
    {
        var declaration = new IconDeclaration(Name, Name, "svg", Untinted, TwoSizes, 0, 0);

        var screen = RuntimeIcons.Load(ScreenName, BakeTarget.Metal, [new(Name, Vector, "svg", Untinted, TwoSizes)], CancellationToken.None);
        var baked = IconBaker.Bake(Vector, declaration, BakeTarget.Metal, CancellationToken.None);

        await Assert.That(screen.Source(0).ToArray()).IsEquivalentTo(baked.Bytes);
    }

    /// <summary>Verifies that a source the bake refuses is refused with the reason, rather than loaded as something that is not baked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Load_RefusedSources_Throw()
    {
        await Assert.That(static () => Load(new(Name, ReadOnlyMemory<byte>.Empty))).Throws<InvalidDataException>();
        await Assert.That(static () => Load(new(Name, Noise))).Throws<InvalidDataException>();
        await Assert.That(static () => Load(new(Name, Vector, string.Empty, string.Empty, "x"))).Throws<InvalidDataException>();
        await Assert.That(static () => Load(new(Name, FollowsColor, "svg", Untinted, string.Empty))).Throws<InvalidDataException>();
    }

    /// <summary>Verifies the arguments the load refuses.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Load_BadArguments_Throw()
    {
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();
        var token = cancelled.Token;

        await Assert.That(static () => RuntimeIcons.Load(string.Empty, BakeTarget.Vulkan, [], CancellationToken.None)).Throws<ArgumentException>();
        await Assert.That(static () => RuntimeIcons.Load(ScreenName, BakeTarget.Vulkan, null!, CancellationToken.None)).Throws<ArgumentNullException>();
        await Assert.That(static () => RuntimeIcons.Load(ScreenName, BakeTarget.None, [], CancellationToken.None)).Throws<ArgumentException>();
        await Assert.That(static () => Load(new(string.Empty, Vector))).Throws<ArgumentException>();
        await Assert.That(static () => Load(new(Name, Vector), new(Name, Vector))).Throws<ArgumentException>();
        await Assert.That(() => RuntimeIcons.Load(ScreenName, BakeTarget.Vulkan, [new(Name, Vector)], token)).Throws<OperationCanceledException>();
    }

    /// <summary>Verifies that loading from files reads each file and gives the same screen as loading its bytes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LoadAsync_ReadsTheFiles()
    {
        using var folder = new IconFolder();
        var path = folder.Write(IconSamples.MarkFile, IconSamples.Svg(IconSamples.Red));

        var fromFiles = await RuntimeIcons.LoadAsync(ScreenName, BakeTarget.Vulkan, [new(Name, path)], CancellationToken.None);
        var fromBytes = Load(new(Name, Vector));

        await Assert.That(fromFiles.Source(0).ToArray()).IsEquivalentTo(fromBytes.Source(0).ToArray());
    }

    /// <summary>Verifies the files the load refuses: one that is not there, a path that is empty, and a list that is missing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LoadAsync_BadFiles_Throw()
    {
        using var folder = new IconFolder();
        var gone = folder.Combine("gone.svg");

        await Assert.That(async () => await RuntimeIcons.LoadAsync(ScreenName, BakeTarget.Vulkan, [new(Name, gone)], CancellationToken.None)).Throws<FileNotFoundException>();
        await Assert.That(static async () => await RuntimeIcons.LoadAsync(ScreenName, BakeTarget.Vulkan, [new(Name, string.Empty)], CancellationToken.None)).Throws<ArgumentException>();
        await Assert.That(static async () => await RuntimeIcons.LoadAsync(ScreenName, BakeTarget.Vulkan, null!, CancellationToken.None)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that what is loaded at run time goes when its screen goes: the set holds nothing of it afterwards.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Screen_LoadedAtRunTime_IsReleasedWhenItGoes()
    {
        var screen = Load(new(Name, Vector));
        using var set = new IconSet(BakeTarget.Vulkan);

        var lease = set.Open(screen);
        var held = set.HeldBytes;
        lease.Dispose();

        await Assert.That(held).IsGreaterThan(0);
        await Assert.That(set.Count).IsEqualTo(0);
        await Assert.That(set.AssetCount).IsEqualTo(0);
        await Assert.That(set.HeldBytes).IsEqualTo(0);
    }

    /// <summary>Verifies that the short forms of an icon ask for the source's own kind and the usual sizes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RuntimeIcon_ShortConstructor_FollowsTheSourceAndMakesTheUsualSizes()
    {
        var icon = new RuntimeIcon(Name, Noise);
        var file = new RuntimeIconFile(Name, "a.svg");

        await Assert.That(icon.Kind + icon.Tint + icon.Sizes).IsEmpty();
        await Assert.That(file.Kind + file.Tint + file.Sizes).IsEmpty();
    }

    /// <summary>Fuzzes the load: any bytes under any kind, tint and sizes either load as a screen the loader accepts or are refused with the reason.</summary>
    [Test]
    [Category("Fuzz")]
    public void Load_AnySource_LoadsOrIsRefused() =>
        Gen.Select(Gen.Byte.Array[0, MostNoise], Gen.OneOf(string.Empty, "svg", "bitmap"), Gen.OneOf(string.Empty, "true", Untinted), Sizes, Gen.Enum<BakeTarget>()).Sample(
            static (bytes, kind, tint, sizes, target) =>
            {
                try
                {
                    var screen = RuntimeIcons.Load(ScreenName, target, [new(Name, bytes, kind, tint, sizes)], CancellationToken.None);
                    using var set = new IconSet(target);
                    using var lease = set.Open(screen);
                    if (set.Count != 1 || set.HeldBytes <= 0)
                    {
                        throw new InvalidOperationException("The screen did not load.");
                    }
                }
                catch (Exception problem) when (problem is InvalidDataException or ArgumentException)
                {
                    // Refusing the bytes, or an end point that is none, is what the load is for.
                }
            },
            iter: FuzzCounts.CostlyIterations);

    /// <summary>Fuzzes the names: any names are loaded once each, or the screen is refused, and what is loaded is what the screen's names say.</summary>
    [Test]
    [Category("Fuzz")]
    public void Load_AnyNames_AreLoadedOnceEach() =>
        Gen.String[0, 4].Array[0, 4].Sample(
            static names =>
            {
                var icons = names.Select(static name => new RuntimeIcon(name, Vector)).ToArray();
                try
                {
                    var screen = RuntimeIcons.Load(ScreenName, BakeTarget.Vulkan, icons, CancellationToken.None);
                    if (!screen.Names.SequenceEqual(names))
                    {
                        throw new InvalidOperationException("The names are not the icons'.");
                    }
                }
                catch (ArgumentException)
                {
                    if (names.Length == names.Distinct().Count() && Array.TrueForAll(names, static name => name.Length > 0))
                    {
                        throw;
                    }
                }
            },
            iter: FuzzCounts.CostlyIterations);

    /// <summary>Loads an icon for a screen on the Linux end point.</summary>
    /// <param name="icon">The icon.</param>
    /// <returns>The screen.</returns>
    private static BakedScreen Load(RuntimeIcon icon) => RuntimeIcons.Load(ScreenName, BakeTarget.Vulkan, [icon], CancellationToken.None);

    /// <summary>Loads two icons for a screen on the Linux end point.</summary>
    /// <param name="first">The first icon.</param>
    /// <param name="second">The second icon.</param>
    /// <returns>The screen.</returns>
    private static BakedScreen Load(RuntimeIcon first, RuntimeIcon second) => RuntimeIcons.Load(ScreenName, BakeTarget.Vulkan, [first, second], CancellationToken.None);
}
