// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Windows.Accessibility;
using HyperPresentation.Platform.Windows.Accessibility.Uia;
using HyperPresentation.Platform.Windows.Shell;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using Microsoft.Extensions.Logging.Abstractions;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Fuzzes the parts of the Windows window that decide without calling Windows, so they run on every system.</summary>
[SupportedOSPlatform("windows")]
public sealed class Win32PiecesFuzzTests
{
    /// <summary>The longest generated text.</summary>
    private const int LongestText = 12;

    /// <summary>The bytes of a bitmap header.</summary>
    private const int HeaderSize = 40;

    /// <summary>The largest side of a generated bitmap.</summary>
    private const int LargestSide = 4096;

    /// <summary>The bits of a pointer message's button that the fuzz varies.</summary>
    private const int Buttons = 8;

    /// <summary>Verifies that any message with any words reads into an event, or into none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyKnownMessage_ReadsItsOwnKindOfEvent()
    {
        var checkedCases = 0;

        // Close, size, paint, the key, pointer, wheel and character messages, and one that means nothing.
        var message = Gen.OneOf<uint>(
            0x0010,
            0x0005,
            0x000F,
            0x0100,
            0x0101,
            0x0104,
            0x0105,
            0x0200,
            0x02A3,
            0x0201,
            0x0202,
            0x0204,
            0x0205,
            0x0207,
            0x0208,
            0x020A,
            0x020E,
            0x0102,
            0x0400);
        var primary = Gen.OneOf(Gen.UInt[0, Buttons * Buttons].Select(static value => (ulong)value), Gen.Const(0xD800UL), Gen.ULong);
        Gen.Select(message, primary, Gen.Long, Gen.UInt).Sample(
            (code, word, place, modifiers) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var read = Win32MessageReader.Read(code, (nuint)word, (nint)place, modifiers);
                return Enum.IsDefined(read.Kind);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that any pointer shape has a system cursor and any bitmap size is written top line first.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCursorAndBitmap_AreDescribed()
    {
        var checkedCases = 0;
        var side = Gen.Int[1, LargestSide];
        Gen.Select(Gen.Enum<PointerCursor>(), side, side).Sample(
            (cursor, width, height) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var header = new byte[HeaderSize];
                unsafe
                {
                    fixed (byte* first = header)
                    {
                        Win32Cursors.WriteBitmapHeader(first, new(width, height));
                    }
                }

                var shape = Win32Cursors.For(cursor);
                var written = MemoryMarshal.Cast<byte, int>(header);
                return shape != 0 && (cursor != PointerCursor.Arrow || shape == Win32Cursors.Arrow)
                    && written[0] == HeaderSize && written[1] == width && written[1 + 1] == -height;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that what was made for a window is kept or let go as asked, and a window that was never made is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyWindowAndBackend_AreKeptOrRefused()
    {
        var checkedCases = 0;
        var error = Gen.OneOf((Exception)new InvalidOperationException(), new DllNotFoundException(), new EntryPointNotFoundException(), new ArgumentException("other"));
        Gen.Select(error, Gen.Bool, Gen.Bool, Gen.Long).Sample(
            (failure, usable, made, handle) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var stream = new MemoryStream();
                var kept = Win32GpuBackends.KeptIf(stream, usable);
                var used = Win32GpuBackends.WhenMade(made ? "made" : null, handle, static (text, number) => text + number);
                var backing = new CpuRenderBackend(static (_, _, _) => { });
                var backend = made ? backing : null;
                Win32Window.Resize(backend, new(1, 1));
                var opened = made && ReferenceEquals(Win32Window.Opened(backend), backend);
                var refused = !made && Refuses<InvalidOperationException>(static () => _ = Win32Window.Opened(null));
                var self = GCHandle.Alloc(stream);
                var number = usable ? (nint)handle : 0;
                var created = number != 0
                    ? Win32Window.Created(number, self) == number
                    : Refuses<PlatformNotSupportedException>(() => _ = Win32Window.Created(0, self));
                if (number != 0)
                {
                    self.Free();
                }

                Win32Window.Release(backend);
                if (!made)
                {
                    backing.Dispose();
                }

                return (kept is null) != usable && stream.CanRead == usable && (used is null) != made && (opened || refused) && created
                    && Win32GpuBackends.MeansNoDirect3D12(failure) == failure is not ArgumentException;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that the answers Windows gives about screen readers, full screen and the Shell's paths are read as they are.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySystemAnswer_IsReadAsGiven()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[-1, 1], Gen.Int[-1, 1], Gen.Bool, Gen.Bool, Gen.String[Gen.Char.AlphaNumeric, 0, LongestText].Null()).Sample(
            (read, value, flag, windows, path) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var pointer = path is null ? 0 : Marshal.StringToHGlobalUni(path);
                var named = path is null
                    ? Refuses<IOException>(() => _ = CommonItemDialog.PathText(pointer))
                    : CommonItemDialog.PathText(pointer) == path;
                Marshal.FreeHGlobal(pointer);
                unsafe
                {
                    var screen = stackalloc int[1 + 1 + 1 + 1];
                    if (Win32FullScreen.FillScreen(0, value, 0, screen))
                    {
                        return false;
                    }
                }

                return named
                    && WindowsAccessibilityServer.FlagSet(read, value) == (read != 0 && value != 0)
                    && WindowsAccessibilityServer.IsListening(value, () => flag) == (value != 0 || flag)
                    && WindowsAccessibilityServer.IsListening(windows, () => value, () => flag) == (windows && (value != 0 || flag));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that requests are filled with their sizes, variants compare by value and a window hook ignores what is not its own.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRequestAndVariant_HoldWhatTheyAreGiven()
    {
        var checkedCases = 0;
        var landmark = Gen.OneOf(Gen.OneOf("main", "navigation", "search", "form"), Gen.String[0, LongestText]);
        Gen.Select(Gen.Long, Gen.UInt, Gen.Int, Gen.Int, landmark).Sample(
            (window, color, first, second, kind) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var choice = new ColorChoice((nint)window, color, (nint)first, (uint)second);
                var track = new TrackMouseRequest((nint)window);
                var one = ComVariant.FromInt32(first);
                var other = ComVariant.FromInt32(second);
                var target = GCHandle.Alloc(kind);
                var pointer = (nuint)GCHandle.ToIntPtr(target);
                var ignored = UiaWindowHook.Handle(color, (nuint)first, second, pointer) == 0
                    && ReferenceEquals(UiaWindowHook.LoggerOf(pointer), NullLogger.Instance) && ReferenceEquals(UiaWindowHook.LoggerOf(0), NullLogger.Instance);
                target.Free();
                return ignored && choice.Owner == (nint)window && choice.Result == color && choice.Size != 0 && track.Window == (nint)window && track.Size != 0
                    && (one == other) == (first == second) && (one != other) == (first != second) && one.Equals((object)other) == (first == second)
                    && (first != second || one.GetHashCode() == other.GetHashCode()) && !one.Equals(ComVariant.FromBoolean(first > 0))
                    && ComVariant.FromDouble(first).Equals(ComVariant.FromDouble(first)) && UiaRoles.LandmarkNumber(kind) > 0;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Determines whether an action throws an exception of a kind.</summary>
    /// <typeparam name="T">The kind.</typeparam>
    /// <param name="action">The action.</param>
    /// <returns>Whether it threw that kind.</returns>
    private static bool Refuses<T>(Action action)
        where T : Exception
    {
        try
        {
            action();
            return false;
        }
        catch (T)
        {
            return true;
        }
    }
}
