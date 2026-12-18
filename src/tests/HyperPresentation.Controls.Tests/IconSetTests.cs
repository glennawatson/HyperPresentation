// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Icons;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that a window's icons are loaded when a screen opens and let go, with their surfaces, when it goes.</summary>
public sealed class IconSetTests
{
    /// <summary>The side the tests draw icons at.</summary>
    private const int Side = BakedSamples.Medium;

    /// <summary>The ink the controls draw in, as 0xAARRGGBB.</summary>
    private const uint Ink = 0xFF0000FF;

    /// <summary>The name of the first screen.</summary>
    private const string First = "First";

    /// <summary>The class name of the second screen.</summary>
    private const string Later = "Second";

    /// <summary>The name of the icon that is a mask.</summary>
    private const string Mark = "mark";

    /// <summary>The name of the icon that is a picture.</summary>
    private const string Art = "art";

    /// <summary>The number of icons of a screen with the mask and the picture.</summary>
    private const int Both = 2;

    /// <summary>The times a screen is opened and left while another thread reads.</summary>
    private const int Churns = 200;

    /// <summary>Verifies that opening a screen loads its icons by name, and that disposing the lease lets go of them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_LoadsTheScreensIconsAndDisposeLetsGo()
    {
        using var frame = new CpuFrame(Side, Side);
        using var set = new IconSet(BakeTarget.Vulkan, frame.Shapes);
        var lease = set.Open(Screen(First, Mark, Art));
        var found = set.TryGet(Mark, out var image);
        _ = frame.Shapes.Icon(new(image!, Side, image!.ColorFor(Ink)));

        await Assert.That(found).IsTrue();
        await Assert.That(set.Count).IsEqualTo(Both);
        await Assert.That(set.AssetCount).IsEqualTo(Both);
        await Assert.That(set.SurfaceCount).IsEqualTo(1);
        await Assert.That(set.HeldBytes).IsGreaterThan(0);
        await Assert.That(lease.Names.Count).IsEqualTo(Both);
        await Assert.That(set.Target).IsEqualTo(BakeTarget.Vulkan);

        lease.Dispose();
        lease.Dispose();

        await Assert.That(lease.IsReleased).IsTrue();
        await Assert.That(set.Count).IsEqualTo(0);
        await Assert.That(set.AssetCount).IsEqualTo(0);
        await Assert.That(set.SurfaceCount).IsEqualTo(0);
        await Assert.That(set.HeldBytes).IsEqualTo(0);
        await Assert.That(set.TryGet(Mark, out _)).IsFalse();
    }

    /// <summary>Verifies that an icon two screens share is loaded once and stays until the last screen goes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_SharesWhatTwoScreensNeed()
    {
        using var frame = new CpuFrame(Side, Side);
        using var set = new IconSet(BakeTarget.Vulkan, frame.Shapes);
        var first = set.Open(Screen(First, Mark));
        var second = set.Open(Screen(Later, Mark, Art));
        _ = set.TryGet(Mark, out var image);
        _ = frame.Shapes.Icon(new(image!, Side, Ink));

        first.Dispose();

        await Assert.That(set.TryGet(Mark, out _)).IsTrue();
        await Assert.That(set.SurfaceCount).IsEqualTo(1);
        await Assert.That(set.Count).IsEqualTo(Both);

        second.Dispose();

        await Assert.That(set.Count).IsEqualTo(0);
        await Assert.That(set.SurfaceCount).IsEqualTo(0);
    }

    /// <summary>Verifies that two names with the same pixels are one asset, whose surfaces stay until the last of the names goes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_NamesWithTheSamePixels_ShareOneAsset()
    {
        using var frame = new CpuFrame(Side, Side);
        using var set = new IconSet(BakeTarget.Vulkan, frame.Shapes);
        var first = set.Open(Screen(First, Mark));
        var second = set.Open(BakedBytes.Screen(Later, BakeTarget.Vulkan, [new("twin", BakedSamples.SquareMask(BakeTarget.Vulkan))]));
        _ = set.TryGet(Mark, out var image);
        _ = frame.Shapes.Icon(new(image!, Side, Ink));

        first.Dispose();

        await Assert.That(set.Count).IsEqualTo(1);
        await Assert.That(set.AssetCount).IsEqualTo(1);
        await Assert.That(set.SurfaceCount).IsEqualTo(1);

        second.Dispose();

        await Assert.That(set.AssetCount).IsEqualTo(0);
        await Assert.That(set.SurfaceCount).IsEqualTo(0);
    }

    /// <summary>Verifies that letting go of names that were never loaded changes nothing, and that a set with no cache holds no surfaces.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Release_NamesThatAreNotLoaded_AreIgnored()
    {
        using var set = new IconSet(BakeTarget.Vulkan);
        using var lease = set.Open(Screen(First, Mark));

        set.Release(["ghost"]);

        await Assert.That(set.Count).IsEqualTo(1);
        await Assert.That(set.SurfaceCount).IsEqualTo(0);
    }

    /// <summary>Verifies that a name two screens give other pixels is refused and leaves nothing of the screen that was refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_RefusesANameWithOtherPixelsAndRollsBack()
    {
        using var set = new IconSet(BakeTarget.Vulkan);
        using var first = set.Open(Screen(First, Mark));
        var clash = BakedBytes.Screen(Later, BakeTarget.Vulkan, [new(Art, BakedSamples.RedPicture(BakeTarget.Vulkan)), new(Mark, BakedSamples.RedPicture(BakeTarget.Vulkan))]);

        await Assert.That(() => set.Open(clash)).Throws<InvalidDataException>();
        await Assert.That(set.Count).IsEqualTo(1);
        await Assert.That(set.TryGet(Art, out _)).IsFalse();
    }

    /// <summary>Verifies that a screen baked for another end point, bytes the loader refuses, a missing screen and a set that was disposed are refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_RefusesWhatTheEndPointCannotLoad()
    {
        var set = new IconSet(BakeTarget.Vulkan);
        var other = BakedBytes.Screen("Other", BakeTarget.Metal, [new(Mark, BakedSamples.SquareMask(BakeTarget.Metal))]);
        var damaged = BakedBytes.Screen("Damaged", BakeTarget.Vulkan, [new(Mark, [1, Both, 1 + Both])]);

        await Assert.That(() => set.Open(other)).Throws<InvalidDataException>();
        await Assert.That(() => set.Open(damaged)).Throws<InvalidDataException>();
        await Assert.That(() => set.Open(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => set.Release(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => set.UseShapes(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => new IconSet(BakeTarget.Vulkan, null!)).Throws<ArgumentNullException>();

        set.Dispose();
        set.Dispose();

        await Assert.That(() => set.Open(Screen("Late", Mark))).Throws<ObjectDisposedException>();
    }

    /// <summary>Verifies that after the window's surfaces are made again, as after a lost device, letting go reaches the new ones.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UseShapes_LetsGoOfTheNewCachesSurfaces()
    {
        using var frame = new CpuFrame(Side, Side);
        using var again = new CpuFrame(Side, Side);
        using var set = new IconSet(BakeTarget.Vulkan, frame.Shapes);
        var lease = set.Open(Screen(First, Mark));
        set.UseShapes(again.Shapes);
        _ = set.TryGet(Mark, out var image);
        _ = again.Shapes.Icon(new(image!, Side, Ink));

        lease.Dispose();

        await Assert.That(again.Shapes.IconCount).IsEqualTo(0);
    }

    /// <summary>Verifies that finding an icon needs no lock: threads that read while screens open and leave always find an icon a screen keeps open.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryGet_WhileScreensOpenAndLeave_AlwaysFindsAnIconAScreenKeepsOpen()
    {
        using var set = new IconSet(BakeTarget.Vulkan);
        using var kept = set.Open(Screen(First, Mark));
        var churn = Screen(Later, Art);
        var done = false;
        var reader = Task.Run(() =>
        {
            var misses = 0;
            while (!Volatile.Read(ref done))
            {
                misses += set.TryGet(Mark, out _) ? 0 : 1;
                _ = set.TryGet(Art, out _);
            }

            return misses;
        });

        for (var i = 0; i < Churns; i++)
        {
            using var lease = set.Open(churn);
        }

        Volatile.Write(ref done, true);

        await Assert.That(await reader).IsEqualTo(0);
        await Assert.That(set.TryGet(Art, out _)).IsFalse();
        await Assert.That(set.Count).IsEqualTo(1);
    }

    /// <summary>Verifies that a set that is disposed finds no icon.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_FindsNoIconAfter()
    {
        var set = new IconSet(BakeTarget.Vulkan);
        _ = set.Open(Screen(First, Mark));

        set.Dispose();

        await Assert.That(set.TryGet(Mark, out _)).IsFalse();
    }

    /// <summary>Makes a screen of the sample icons.</summary>
    /// <param name="screen">The screen's class.</param>
    /// <param name="names">The icons' names: <c>mark</c> is a mask and any other a picture.</param>
    /// <returns>The screen.</returns>
    private static BakedScreen Screen(string screen, params string[] names)
    {
        var icons = new NamedIcon[names.Length];
        for (var i = 0; i < icons.Length; i++)
        {
            icons[i] = new(names[i], names[i] == Mark ? BakedSamples.SquareMask(BakeTarget.Vulkan) : BakedSamples.RedPicture(BakeTarget.Vulkan));
        }

        return BakedBytes.Screen(screen, BakeTarget.Vulkan, icons);
    }
}
