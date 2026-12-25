// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Text;
using CsCheck;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Rendering.Web;
using HyperPresentation.Testing;

namespace HyperPresentation.Platform.Browser.Tests;

/// <summary>Checks that a tile keeps its pixels and one texture, retires each texture once, and that the page's modules are found and addressed.</summary>
public sealed class WebTileSurfaceTests
{
    /// <summary>The tile's width.</summary>
    private const int Width = 8;

    /// <summary>The tile's height.</summary>
    private const int Height = 4;

    /// <summary>The bytes of one pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The number of the first texture.</summary>
    private const int FirstTexture = 5;

    /// <summary>The number of the second texture.</summary>
    private const int SecondTexture = 6;

    /// <summary>The most textures a fuzzed tile is given.</summary>
    private const int MostTextures = 12;

    /// <summary>The longest fuzzed module source.</summary>
    private const int LongestSource = 64;

    /// <summary>What the address of a module starts with.</summary>
    private const string AddressPrefix = "data:text/javascript;base64,";

    /// <summary>Verifies that a new tile has its size and no texture, and that its pixels are dirty once when new and once after each write.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Tile_KeepsItsPixels()
    {
        using var tile = (WebTileSurface)new WebSurfaceFactory().Create(Width, Height);
        var first = tile.TakeDirty();
        var wrote = tile.Write(byte.MaxValue, static (RenderTarget target, in byte value) =>
        {
            target.Pixels.Fill(value);
            return true;
        });
        var dirty = tile.TakeDirty();
        var again = tile.TakeDirty();
        var leased = tile.TryLease(out var pixels);
        var last = pixels[^1];
        var length = pixels.Length;
        tile.EndLease();

        await Assert.That(tile.Width).IsEqualTo(Width);
        await Assert.That(tile.Height).IsEqualTo(Height);
        await Assert.That(tile.Stride).IsEqualTo(Width * BytesPerPixel);
        await Assert.That(tile.ByteSize).IsEqualTo(Width * Height * BytesPerPixel);
        await Assert.That(tile.Texture).IsEqualTo(QuadTextures.White);
        await Assert.That(((IPixelBackedSurface)tile).PixelStore.Width).IsEqualTo(Width);
        await Assert.That(first && wrote && dirty && leased).IsTrue();
        await Assert.That(again).IsFalse();
        await Assert.That(last).IsEqualTo(byte.MaxValue);
        await Assert.That(length).IsEqualTo(Width * Height * BytesPerPixel);
    }

    /// <summary>Verifies that a second texture retires the first to the backend that made it, and that disposing retires the one kept.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Tile_RetiresEachTextureOnce()
    {
        var one = new ConcurrentQueue<int>();
        var two = new ConcurrentQueue<int>();
        var tile = new WebTileSurface(Width, Height);
        var kept = tile.TryAttach(FirstTexture, one);
        var byOne = tile.IsUploadedBy(one);
        var moved = tile.TryAttach(SecondTexture, two);
        var texture = tile.Texture;
        tile.Dispose();
        tile.Dispose();
        var late = tile.TryAttach(FirstTexture, one);

        await Assert.That(kept && byOne && moved).IsTrue();
        await Assert.That(texture).IsEqualTo(SecondTexture);
        await Assert.That(tile.IsUploadedBy(one) || tile.IsUploadedBy(two)).IsFalse();
        await Assert.That(late).IsFalse();
        await Assert.That(tile.IsDisposed).IsTrue();
        await Assert.That(tile.TryLease(out _)).IsFalse();
        await Assert.That(one).IsEquivalentTo([FirstTexture, FirstTexture]);
        await Assert.That(two).IsEquivalentTo([SecondTexture]);
        await Assert.That(() => tile.TryAttach(FirstTexture, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that however many textures a tile is given, and whenever it is disposed, every one but the one it keeps is retired exactly once.</summary>
    [Test]
    [Category("Fuzz")]
    public void Tile_AnyTexturesAndDisposal_RetiresEachExactlyOnce() =>
        Gen.Select(Gen.Int[0, MostTextures], Gen.Int[0, MostTextures], Gen.Bool).Sample(
            static (count, disposeAt, disposes) =>
            {
                var retired = new ConcurrentQueue<int>();
                var tile = new WebTileSurface(Width, Height);
                for (var texture = 1; texture <= count; texture++)
                {
                    if (disposes && texture == disposeAt)
                    {
                        tile.Dispose();
                    }

                    _ = tile.TryAttach(texture, retired);
                }

                var keptBack = !retired.Contains(tile.Texture);
                tile.Dispose();
                return keptBack && retired.Order().SequenceEqual(Enumerable.Range(1, count));
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Verifies that both of the page's modules are in their assemblies, and that a resource that is not there is named in the error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Modules_AreEmbedded()
    {
        var device = Encoding.UTF8.GetString(EmbeddedModules.Read(typeof(EmbeddedModules).Assembly, "HyperPresentation.Rendering.Web.WebGl2.js"));
        var page = Encoding.UTF8.GetString(EmbeddedModules.Read(typeof(BrowserWindow).Assembly, "HyperPresentation.Platform.Browser.Browser.js"));

        await Assert.That(device).Contains("export function draw(");
        await Assert.That(page).Contains("export function listen(");
        await Assert.That(Module("BrowserStorage.js")).Contains("export async function storageOpen(");
        await Assert.That(Module("BrowserAria.js")).Contains("export function ariaAttach(");
        await Assert.That(Module("BrowserSound.js")).Contains("export function soundOpen(");
        await Assert.That(Module("BrowserVideo.js")).Contains("export function videoOpen(");
        await Assert.That(static () => EmbeddedModules.Read(typeof(EmbeddedModules).Assembly, "Missing.js")).Throws<InvalidOperationException>();
        await Assert.That(static () => EmbeddedModules.Read(null!, "Missing.js")).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that any source is addressed as a data URL that holds the same bytes.</summary>
    [Test]
    [Category("Fuzz")]
    public void Modules_AnySource_IsAddressedWhole() =>
        Gen.Byte.Array[0, LongestSource].Sample(
            static source =>
            {
                var address = EmbeddedModules.AddressOf(source);
                return address.StartsWith(AddressPrefix, StringComparison.Ordinal)
                    && Convert.FromBase64String(address[AddressPrefix.Length..]).AsSpan().SequenceEqual(source);
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Reads one of the page's modules from the browser platform's assembly.</summary>
    /// <param name="file">The module's file name.</param>
    /// <returns>The module's source.</returns>
    private static string Module(string file) =>
        Encoding.UTF8.GetString(EmbeddedModules.Read(typeof(BrowserWindow).Assembly, $"HyperPresentation.Platform.Browser.{file}"));
}
