// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Text;
using CsCheck;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Checks the values a window reports and takes (events, states, text, clipboard pictures, dialogs, drops and native menus)
/// over any input. <see cref="INativeMenuBar"/> has no fuzz test: only the Cocoa window implements it, no code in this library
/// calls it, and a test against a stand-in would only test the stand-in.
/// </summary>
public sealed class WindowValuesFuzzTests
{
    /// <summary>The largest side of a generated picture.</summary>
    private const int MostSide = 16;

    /// <summary>The size of a bitmap's two headers.</summary>
    private const int BitmapHeader = 54;

    /// <summary>The size of a bitmap's information header.</summary>
    private const int BitmapInformation = 40;

    /// <summary>The offset of the pixels' place in a bitmap.</summary>
    private const int PixelsAtOffset = 10;

    /// <summary>The offset of the information header's size.</summary>
    private const int InformationOffset = 14;

    /// <summary>The offset of the width.</summary>
    private const int WidthOffset = 18;

    /// <summary>The offset of the height.</summary>
    private const int HeightOffset = 22;

    /// <summary>The offset of the plane count.</summary>
    private const int PlanesOffset = 26;

    /// <summary>The offset of the bits per pixel.</summary>
    private const int BitsOffset = 28;

    /// <summary>The bits of a generated bitmap's pixel.</summary>
    private const short BitsPerPixel = 24;

    /// <summary>The most bytes of pixels after a generated header.</summary>
    private const int MostPayload = 256;

    /// <summary>A side so large that two of them are more pixels than a paste takes.</summary>
    private const int TooLarge = 20_000;

    /// <summary>Gets strings that mix plain text with characters that are longer than one unit.</summary>
    private static Gen<string> Texts { get; } = Gen.OneOf("a", " ", "\n", "é", "€", "中", "\U0001F600", "́", "\0").Array[0, MostSide]
        .Select(string.Concat);

    /// <summary>Gets sides of pictures, mostly small and sometimes impossible.</summary>
    private static Gen<int> Sides { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Int[1, MostSide]),
        (FuzzCounts.Rare, Gen.OneOf(Gen.Const(0), Gen.Const(-1), Gen.Const(TooLarge), Gen.Const(int.MaxValue), Gen.Const(int.MinValue))));

    /// <summary>Verifies that any complete picture survives a trip through a PNG, and an incomplete one is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPicture_RoundTripsThroughPngOrIsRefused()
    {
        var checkedCases = 0;
        var side = Gen.Int[-1, MostSide];
        Gen.Select(side, side, Gen.Int[-1, 1], Gen.Int).Sample(
            (width, height, extra, seed) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var pixels = new byte[Math.Max(0, (Math.Max(0, width) * Math.Max(0, height) * ClipboardImage.BytesPerPixel) + extra)];
                for (var i = 0; i < pixels.Length; i++)
                {
                    pixels[i] = (byte)(seed ^ (i * BitmapHeader));
                }

                var image = new ClipboardImage(width, height, pixels);
                if (!image.IsComplete)
                {
                    return Refuses(image);
                }

                var back = ClipboardPictures.FromEncoded(ClipboardPictures.ToPng(image, CancellationToken.None), CancellationToken.None);
                return back is { IsComplete: true } && back.Width == width && back.Height == height && back.Rgba.Span.SequenceEqual(pixels);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that any pasted bytes, with any claimed size, give a complete picture or none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPastedBytes_GiveACompletePictureOrNone()
    {
        var checkedCases = 0;
        var bitmaps = Gen.Select(Sides, Sides, Gen.Byte.Array[0, MostPayload], Bitmap);
        Gen.OneOf(bitmaps, Gen.Byte.Array[0, MostPayload]).Sample(
            encoded =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ClipboardPictures.FromEncoded(encoded, CancellationToken.None) is null or { IsComplete: true };
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
        await Assert.That(ClipboardPictures.FromEncoded(Bitmap(TooLarge, TooLarge, []), CancellationToken.None)).IsNull();
    }

    /// <summary>Verifies that a claimed size is taken only when it has pixels and no more than a paste holds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyClaimedSize_IsTakenOnlyWithinTheLimit()
    {
        var checkedCases = 0;
        Gen.Select(Sides, Sides).Sample(
            (width, height) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var pixels = (System.Numerics.BigInteger)width * height;
                return ClipboardPictures.CanPaste(width, height) == (width > 0 && height > 0 && pixels <= 1 << 26);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that committed text is reported one character at a time with the held keys.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCommittedText_IsReportedACharacterAtATime()
    {
        var checkedCases = 0;
        Gen.Select(Texts.Null(), Gen.UInt).Sample(
            (text, modifiers) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var typed = new StringBuilder();
                var held = true;
                var events = new Signal<WindowEvent>();
                using var subscription = events.SubscribeSafe(
                    windowEvent =>
                    {
                        held &= windowEvent.Kind == WindowEventKind.TextInput && windowEvent.Modifiers == modifiers && windowEvent.Held == (KeyModifiers)modifiers;
                        _ = typed.Append(new Rune(windowEvent.Code));
                    },
                    static _ => { });
                TextCommits.Report(text, modifiers, events);
                return held && typed.ToString() == (text ?? string.Empty);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that any byte offset in text gives the place of the last whole character before it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyByteOffset_GivesTheCharacterBoundaryBeforeIt()
    {
        var checkedCases = 0;
        Gen.Select(Texts, Gen.Int[-MostSide, MostSide * sizeof(uint)]).Sample(
            (text, offset) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var index = TextCommits.Utf16IndexOf(text, offset);
                if (offset < 0)
                {
                    return index == -1;
                }

                var expected = 0;
                for (var end = 0; end <= text.Length; end++)
                {
                    var splits = end > 0 && end < text.Length && char.IsSurrogatePair(text[end - 1], text[end]);
                    if (!splits && Encoding.UTF8.GetByteCount(text.AsSpan(0, end)) <= offset)
                    {
                        expected = end;
                    }
                }

                return index == expected;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that any window event keeps its fields and reads its code as a key or buttons.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyWindowEvent_ReadsItsCodeAndHeldKeys()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Enum<WindowEventKind>(), Gen.Int, Gen.Int, Gen.UInt, Gen.UInt).Sample(
            (kind, x, y, code, modifiers) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var windowEvent = new WindowEvent(kind, x, y, code, modifiers);
                var (keptKind, keptX, keptY, keptCode, keptModifiers) = windowEvent;
                return new WindowEvent(keptKind, keptX, keptY, keptCode, keptModifiers) == windowEvent
                    && (uint)windowEvent.Key == code && (uint)windowEvent.Buttons == code && (uint)windowEvent.Held == modifiers
                    && WindowEvent.ScrollNotch > 0;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that any window state travels through an event unchanged, and no other event reads as a state.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyWindowState_TravelsThroughItsEvent()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Bool, Gen.Bool, Gen.Bool, Gen.Enum<WindowEventKind>(), Gen.UInt).Sample(
            (maximized, fullScreen, active, kind, code) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var states = WindowStateEvents.Of(maximized, fullScreen, active);
                var read = WindowStateEvents.TryRead(WindowStateEvents.Changed(states), out var back);
                var other = WindowStateEvents.TryRead(new(kind, 0, 0, code, 0), out var from);
                return read && back == states
                    && (states & WindowStates.Maximized) != 0 == maximized
                    && (states & WindowStates.FullScreen) != 0 == fullScreen
                    && (states & WindowStates.Active) != 0 == active
                    && other == (kind == WindowEventKind.StateChanged)
                    && from == (other ? (WindowStates)code : WindowStates.None);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that dismissing any message answers with what its buttons allow, never with an agreement.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDismissedMessage_NeverAgrees()
    {
        var checkedCases = 0;
        Gen.Select(Texts, Texts, Gen.Enum<MessageKind>(), Gen.OneOf(Gen.Enum<MessageButtons>(), Gen.Int.Select(static value => (MessageButtons)value))).Sample(
            (title, message, kind, buttons) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var request = new MessageRequest(title, message, kind, buttons);
                return request.Dismissed != MessageResult.Yes
                    && (request.Dismissed == MessageResult.Ok) == (buttons == MessageButtons.Ok)
                    && (request.Dismissed == MessageResult.No) == (buttons == MessageButtons.YesNo);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that any dialog, drop, composition or caret values keep what they are given and compare by it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDialogAndDropValues_KeepWhatTheyAreGiven()
    {
        var checkedCases = 0;
        Gen.Select(Texts.Array[0, MostSide], Texts, Gen.Int, Gen.Int, Gen.Bool).Sample(
            (paths, text, x, y, flag) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var position = new DropPosition(x, y);
                var drop = new DroppedFiles(paths, position);
                var filter = new FileFilter(text, paths);
                var picker = new FilePickerRequest(text, flag ? text : null, flag, !flag, text);
                var filtered = picker with { Filters = [filter] };
                var composition = new TextComposition(text, x, y);
                var area = new TextInputArea(x, y, y, x);
                var point = new ScreenPoint(x, y);
                var (dropX, dropY) = position;
                var (areaX, areaY, width, height) = area;
                var (pointX, pointY) = point;
                return dropX == x && dropY == y && areaX == x && areaY == y && width == y && height == x && pointX == x && pointY == y
                    && ReferenceEquals(drop.Paths, paths) && drop.Position == position && drop == new DroppedFiles(paths, position)
                    && filter.Name == text && ReferenceEquals(filter.Patterns, paths)
                    && picker.Filters.Count == 0 && filtered.Filters[0] == filter && filtered.Title == text && (picker.SaveName is null) != flag
                    && composition == new TextComposition(text, x, y) && composition.CursorStart == x && composition.CursorEnd == y;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that any native menu keeps its items, a separator stays a separator, and running an item runs its action once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNativeMenu_KeepsItsItems()
    {
        var checkedCases = 0;
        Gen.Select(Texts, Texts.Null(), Gen.Bool, Gen.Bool, Gen.Int[0, MostSide]).Sample(
            (title, shortcut, enabled, isChecked, count) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var runs = 0;
                var children = new NativeMenuItem[count];
                Array.Fill(children, NativeMenuItem.Separator);
                var item = new NativeMenuItem(title, shortcut, enabled, isChecked, false, children, () => runs++);
                item.Run?.Invoke();
                var application = new NativeAppMenu(title, $"{title}1", $"{title}2", $"{title}3");
                var (hide, others, all, quit) = application;
                return runs == 1 && item.Children.Length == count && item.Title == title && item.Shortcut == shortcut
                    && item.IsEnabled == enabled && item.IsChecked == isChecked && !item.IsSeparator
                    && NativeMenuItem.Separator is { IsSeparator: true, Run: null, Children.Length: 0, Title.Length: 0 }
                    && hide == title && others == $"{title}1" && all == $"{title}2" && quit == $"{title}3";
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Checks a picture is refused.</summary>
    /// <param name="image">An incomplete picture.</param>
    /// <returns><see langword="true"/> when encoding it was refused.</returns>
    private static bool Refuses(ClipboardImage image)
    {
        try
        {
            _ = ClipboardPictures.ToPng(image, CancellationToken.None);
            return false;
        }
        catch (ArgumentException)
        {
            return true;
        }
    }

    /// <summary>Makes a bitmap file that claims any size over any pixel bytes.</summary>
    /// <param name="width">The claimed width.</param>
    /// <param name="height">The claimed height.</param>
    /// <param name="payload">The pixel bytes.</param>
    /// <returns>The file.</returns>
    private static byte[] Bitmap(int width, int height, byte[] payload)
    {
        var file = new byte[BitmapHeader + payload.Length];
        "BM"u8.CopyTo(file);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(sizeof(short)), file.Length);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(PixelsAtOffset), BitmapHeader);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(InformationOffset), BitmapInformation);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(WidthOffset), width);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(HeightOffset), height);
        BinaryPrimitives.WriteInt16LittleEndian(file.AsSpan(PlanesOffset), 1);
        BinaryPrimitives.WriteInt16LittleEndian(file.AsSpan(BitsOffset), BitsPerPixel);
        payload.CopyTo(file, BitmapHeader);
        return file;
    }
}
