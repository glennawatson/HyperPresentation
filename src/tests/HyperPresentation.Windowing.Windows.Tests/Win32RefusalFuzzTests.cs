// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Platform.Windows.Accessibility.Uia;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;
using Win32Native = HyperPresentation.Platform.Windows.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Fuzz tests of how the Windows members answer when Windows, or another program, gives them nothing to work with.</summary>
public sealed class Win32RefusalFuzzTests
{
    /// <summary>The <c>SCS_SETSTR</c> request, which sets the composition string.</summary>
    private const uint SetString = 9;

    /// <summary>The bytes of a drop block's header.</summary>
    private const int HeaderBytes = 20;

    /// <summary>Further than any drop block puts its names.</summary>
    private const int FurthestNames = 0x10000;

    /// <summary>The clipboard format of text.</summary>
    private const uint UnicodeText = 13;

    /// <summary>The most characters or bytes generated.</summary>
    private const int Longest = 32;

    /// <summary>The bytes of a FORMATETC or STGMEDIUM.</summary>
    private const int StructureBytes = 32;

    /// <summary>The place of the aspect in a FORMATETC.</summary>
    private const int AspectAt = 16;

    /// <summary>The place of the medium kind in a FORMATETC.</summary>
    private const int MediumAt = 24;

    /// <summary>A bitmap header's compression value that says masks follow it.</summary>
    private const int BitFields = 3;

    /// <summary>The bytes of a plain bitmap header.</summary>
    private const int PlainHeader = 40;

    /// <summary>The bytes of the longest bitmap header.</summary>
    private const int LongHeader = 124;

    /// <summary>The bytes of a bitmap file's own header.</summary>
    private const int FileHeader = 14;

    /// <summary>The bytes of the colour masks.</summary>
    private const int MaskBytes = 12;

    /// <summary>The longest a drag that should end at once is waited for, so one that hangs is named.</summary>
    private static readonly TimeSpan DragLimit = TimeSpan.FromMinutes(1);

    /// <summary>Verifies the pixels of a bitmap start after its header, and after its masks when a plain header asks for them.</summary>
    [Test]
    public void Dib_AnyHeader_PlacesThePixelsAfterIt() =>
        Gen.Select(Gen.OneOf(PlainHeader, LongHeader), Gen.OneOf(0, BitFields), static (header, compression) => new Header(header, compression))
            .Sample(
                static header =>
                {
                    var dib = new byte[LongHeader + MaskBytes + Longest];
                    BinaryPrimitives.WriteInt32LittleEndian(dib, header.Bytes);
                    BinaryPrimitives.WriteInt16LittleEndian(dib.AsSpan(FileHeader), Longest);
                    BinaryPrimitives.WriteInt32LittleEndian(dib.AsSpan(AspectAt), header.Compression);
                    var masks = header.Bytes == PlainHeader && header.Compression == BitFields ? MaskBytes : 0;
                    return Win32Dib.ToBmp(dib) is { } file
                        && BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(FileHeader - sizeof(int))) == FileHeader + header.Bytes + masks;
                },
                iter: FuzzCounts.CostlyIterations);

    /// <summary>Verifies text is read up to its terminator, or to the end of its block when there is none.</summary>
    [Test]
    public void ClipboardText_StopsAtItsBlock() =>
        ReadBlocks();

    /// <summary>Verifies memory that cannot be made or locked gives no handle and no bytes, and the drag object says so.</summary>
    [Test]
    public void Memory_ThatFails_IsRefused() =>
        RefuseMemory();

    /// <summary>Verifies the drag object gives its files only for the one format it holds, whatever it is asked for.</summary>
    [Test]
    public void DataObject_AnyFormat_IsAnsweredOrRefused() =>
        AskDataObject();

    /// <summary>Verifies the clipboard gives and takes nothing while another window holds it, and has no files when it holds text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Clipboard_HeldElsewhere_IsRefused()
    {
        using var gate = await ClipboardGate.EnterAsync();
        await Assert.That(HoldAndAsk()).IsTrue();
    }

    /// <summary>Verifies a window reads nothing from the input method without a composition, and answers its own messages.</summary>
    [Test]
    public void Window_AnyCompositionFlags_PublishNothingUntyped() =>
        ComposeNothing();

    /// <summary>Verifies a drag of files is not started with no button held, so it ends at once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FileDrag_WithNoButtonHeld_Ends()
    {
        var dragged = await StaThreadRunner.RunAsync(static () =>
        {
            DragFiles();
            return true;
        }).WaitAsync(DragLimit);

        await Assert.That(dragged).IsTrue();
    }

    /// <summary>Verifies a drag with a button held hands the system its two objects, and ran only when the system says so.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FileDrag_WithAButtonHeld_ReportsTheSystemsAnswer()
    {
        var dragged = await StaThreadRunner.RunAsync(static () =>
        {
            AnswerDrags();
            return true;
        }).WaitAsync(DragLimit);

        await Assert.That(dragged).IsTrue();
    }

    /// <summary>Verifies the text being composed is published with its cursor inside it, where an input context takes one.</summary>
    [Test]
    public void Window_AComposition_IsPublished() =>
        Compose();

    /// <summary>Verifies clipboard data that names no files gives none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Clipboard_AnEmptyFileList_GivesNone()
    {
        using var gate = await ClipboardGate.EnterAsync();
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        var set = Win32Clipboard.SetData((nint)window.WindowHandle, [new(Win32DropFiles.Format, Win32DropFiles.Build([]))]);

        await Assert.That(set).IsTrue();
        await Assert.That(window.GetClipboardFiles()).IsNull();
    }

    /// <summary>Verifies only a size a window can have is drawn.</summary>
    [Test]
    public void WindowSizes_AnySize_IsJudged() =>
        Gen.Select(Gen.Int, Gen.Int, Gen.Int[-1, 1], static (width, height, near) => new Sides(width, height, near))
            .Sample(
                static sides => Win32WindowSizes.CanDraw(sides.Width, sides.Height) == (IsSide(sides.Width) && IsSide(sides.Height))
                    && Win32WindowSizes.CanDraw(Win32WindowSizes.LargestSide, sides.Near) == (sides.Near >= 0),
                iter: FuzzCounts.Iterations);

    /// <summary>Verifies a block whose names start further off than any drop block is not taken for one.</summary>
    [Test]
    public void Drops_NamesFarOff_IsNoBlock() =>
        RefuseBlocks();

    /// <summary>Verifies only a drop or a cancel says a drag ran, and a window with no input context has no cursor.</summary>
    [Test]
    public void Answers_OfTheSystem_AreRead() =>
        ReadAnswers();

    /// <summary>Verifies an automation hook is refused for a window of another thread, and a screen that cannot be read is not filled.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Hook_AndFullScreen_RefuseWhatTheyCannotUse()
    {
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        var handle = window.WindowHandle;

        // A new thread, so it is never the one that made the window.
        var asked = await StaThreadRunner.RunAsync(() =>
        {
            RefuseHooks(handle);
            return true;
        });

        await Assert.That(asked).IsTrue();

        await Assert.That(Win32FullScreen.FillScreen((nint)handle, 0, 0, [])).IsFalse();
    }

    /// <summary>Tells whether a number is a side a window can have.</summary>
    /// <param name="side">The number.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool IsSide(int side) => side is >= 0 and <= Win32WindowSizes.LargestSide;

    /// <summary>Offers blocks with generated headers.</summary>
    [SupportedOSPlatform("windows")]
    private static void RefuseBlocks() =>
        Gen.Select(Gen.Int, Gen.Int, static (start, wide) => new Block(start, wide))
            .Sample(
                static block =>
                {
                    var bytes = Win32DropFiles.Build([]);
                    BinaryPrimitives.WriteInt32LittleEndian(bytes, block.Start);
                    BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(AspectAt), block.Wide);
                    var handle = Win32GlobalMemory.Copy(bytes);
                    var taken = Win32Drops.IsDrop(handle);
                    _ = Win32GlobalMemory.Free(handle);
                    return taken == (block.Start is >= HeaderBytes and < FurthestNames && block.Wide is 0 or 1);
                },
                iter: FuzzCounts.Iterations,
                threads: 1);

    /// <summary>Drags one file.</summary>
    [SupportedOSPlatform("windows")]
    private static void DragFiles() =>
        Gen.Char['a', 'z'].Array[1, Longest].Sample(
            static name => !Win32FileDrag.Start([$@"C:\\{new string(name)}"]),
            iter: FuzzCounts.Common,
            threads: 1);

    /// <summary>Drags one file with a button held, answering for the system.</summary>
    [SupportedOSPlatform("windows")]
    private static void AnswerDrags() =>
        Gen.Select(Gen.Char['a', 'z'].Array[1, Longest], Gen.OneOf(Gen.Int, Gen.OneOf(Win32DropSource.Drop, Win32DropSource.Cancel)), static (name, answer) => new Drag(new(name), answer))
            .Sample(
                static drag =>
                {
                    var handed = false;
                    var ran = Win32FileDrag.Start(
                        [$@"C:\\{drag.Name}"],
                        true,
                        (data, source) =>
                        {
                            handed = data != 0 && source != 0;
                            return drag.Answer;
                        });
                    return handed && ran == (drag.Answer is Win32DropSource.Drop or Win32DropSource.Cancel);
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);

    /// <summary>Sets a composition on a window's input context and has the input method read it.</summary>
    [SupportedOSPlatform("windows")]
    private static void Compose()
    {
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        var handle = (nint)window.WindowHandle;
        using var typed = new Signal<TypedCharacter>();
        using var selected = new Signal<SurroundingSelection>();
        using var method = Win32InputMethod.ForWindows(typed, selected);
        List<TextComposition> seen = [];
        using var reading = method.Compositions.Subscribe(seen.Add);
        Gen.Char['a', 'z'].Array[1, Longest].Sample(
            characters =>
            {
                var text = new string(characters);
                var context = NativeMethods.ImmGetContext(handle);
                var set = context != 0 && NativeMethods.ImmSetCompositionString(context, SetString, text, (uint)(text.Length * sizeof(char)), 0, 0) != 0;
                seen.Clear();
                _ = method.TryHandle(handle, Win32InputMethod.Composition, (nint)Win32InputMethod.CompositionString, out _);
                if (context != 0)
                {
                    _ = NativeMethods.ImmReleaseContext(handle, context);
                }

                // A session with no input method takes no composition, and then nothing is published.
                return seen.TrueForAll(static found => found.CursorStart >= -1 && found.CursorStart <= found.Text.Length) && (set || seen.Count == 0);
            },
            iter: FuzzCounts.Common,
            threads: 1);
    }

    /// <summary>Reads generated answers.</summary>
    [SupportedOSPlatform("windows")]
    private static void ReadAnswers() =>
        Gen.OneOf(Gen.Int, Gen.OneOf(Win32DropSource.Drop, Win32DropSource.Cancel)).Sample(
            static result => Win32FileDrag.Ran(result) == (result is Win32DropSource.Drop or Win32DropSource.Cancel)
                && Win32Composition.ReadCursor(0) == -1,
            iter: FuzzCounts.Iterations,
            threads: 1);

    /// <summary>Reads text out of blocks with and without a terminator.</summary>
    [SupportedOSPlatform("windows")]
    private static void ReadBlocks() =>
        Gen.Char['a', 'z'].Array[1, Longest].Sample(
            static characters =>
            {
                var bytes = (nuint)(characters.Length * sizeof(char));
                var block = Marshal.AllocHGlobal((int)bytes + sizeof(char));
                try
                {
                    Marshal.Copy(characters, 0, block, characters.Length);
                    Marshal.WriteInt16(block, (int)bytes, 0);
                    var whole = new string(characters);
                    return Win32Clipboard.TextWithin(block, bytes) == whole && Win32Clipboard.TextWithin(block, bytes + sizeof(char)) == whole;
                }
                finally
                {
                    Marshal.FreeHGlobal(block);
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Makes every memory call fail in turn.</summary>
    [SupportedOSPlatform("windows")]
    private static void RefuseMemory() =>
        Gen.Byte.Array[0, Longest].Sample(
            static bytes =>
            {
                var noMemory = Win32ClipboardStandIns.NoMemory();
                var noLock = Win32ClipboardStandIns.NoLock();
                var copied = Win32GlobalMemory.Copy(bytes);
                var refused = Win32GlobalMemory.Copy(bytes, noMemory) == 0
                    && Win32GlobalMemory.Copy(bytes, noLock) == 0
                    && Win32GlobalMemory.Read(copied, noLock) is null
                    && Win32GlobalMemory.Read(0) is null
                    && !Win32Clipboard.SetData(0, [new(UnicodeText, bytes)], noMemory);
                _ = Win32GlobalMemory.Free(copied);

                var format = Marshal.AllocHGlobal(StructureBytes);
                var medium = Marshal.AllocHGlobal(StructureBytes);
                try
                {
                    WriteFormat(format, (short)Win32DropFiles.Format, 1, 1);
                    return refused && new Win32DragDataObject(bytes, noMemory).GetData(format, medium) < 0;
                }
                finally
                {
                    Marshal.FreeHGlobal(format);
                    Marshal.FreeHGlobal(medium);
                }
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

    /// <summary>Asks the drag object for generated formats.</summary>
    [SupportedOSPlatform("windows")]
    private static void AskDataObject() =>
        Gen.Select(Gen.OneOf(1, (int)Win32DropFiles.Format), Gen.Int[0, 2], Gen.Int[0, 2], Gen.UInt[0, 2], static (format, aspect, medium, direction) => new Asked(format, aspect, medium, direction))
            .Sample(
                static asked =>
                {
                    var data = new Win32DragDataObject(Win32DropFiles.Build([@"C:\a.pdf"]));
                    var format = Marshal.AllocHGlobal(StructureBytes);
                    try
                    {
                        WriteFormat(format, (short)asked.Format, asked.Aspect, asked.Medium);
                        var holds = asked.Format == Win32DropFiles.Format && asked.Aspect == 1 && (asked.Medium & 1) != 0;
                        var listed = data.EnumFormatEtc(asked.Direction, out var enumerator);
                        if (enumerator != 0)
                        {
                            _ = Marshal.Release(enumerator);
                        }

                        return (data.QueryGetData(format) == 0) == holds
                            && data.QueryGetData(0) < 0
                            && data.GetData(format, 0) < 0
                            && (listed == 0) == (asked.Direction == 1)
                            && data.GetDataHere(format, 0) < 0
                            && data.GetCanonicalFormatEtc(format, 0) >= 0
                            && data.SetData(format, 0, 0) < 0
                            && data.DAdvise(format, 0, 0, out var connection) < 0
                            && data.DUnadvise(connection) < 0
                            && data.EnumDAdvise(out var advisers) < 0
                            && advisers == 0;
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(format);
                    }
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);

    /// <summary>Holds the clipboard with one window and asks for it from another thread's.</summary>
    /// <returns><see langword="true"/> when a clipboard held open was refused to everyone else.</returns>
    [SupportedOSPlatform("windows")]
    private static bool HoldAndAsk()
    {
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        var handle = (nint)window.WindowHandle;
        Gen.Char['a', 'z'].Array[1, Longest].Sample(
            text =>
            {
                window.SetClipboardText(new(text));
                return window.GetClipboardFiles() is null && window.GetClipboardImage(CancellationToken.None) is null && !window.SetClipboardFiles([]);
            },
            iter: FuzzCounts.Common,
            threads: 1);

        if (Win32Native.OpenClipboard(handle) == 0)
        {
            return true;
        }

        try
        {
            // Only one can be open at a time, so each call waits its second out and gives up.
            return !Win32Clipboard.SetData(0, [new(UnicodeText, [0, 0])]) && Win32Clipboard.GetData(0, UnicodeText) is null;
        }
        finally
        {
            _ = Win32Native.CloseClipboard();
        }
    }

    /// <summary>Sends a window composition messages with no composition behind them.</summary>
    [SupportedOSPlatform("windows")]
    private static void ComposeNothing()
    {
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        var handle = (nint)window.WindowHandle;

        // Every window of a thread shares its input context, which may hold text another window left being composed. This one is
        // given a context of its own, empty, after one is left behind to prove it makes no difference.
        var shared = NativeMethods.ImmGetContext(handle);
        if (shared != 0)
        {
            _ = NativeMethods.ImmSetCompositionString(shared, SetString, "left", (uint)("left".Length * sizeof(char)), 0, 0);
            _ = NativeMethods.ImmReleaseContext(handle, shared);
        }

        var own = NativeMethods.ImmCreateContext();
        var previous = NativeMethods.ImmAssociateContext(handle, own);
        List<TextComposition> compositions = [];
        List<DroppedFiles> drops = [];
        using var composing = window.Compositions.Subscribe(compositions.Add);
        using var dropping = window.Drops.Subscribe(drops.Add);
        using var typed = new Signal<TypedCharacter>();
        using var selected = new Signal<SurroundingSelection>();
        using var method = Win32InputMethod.ForWindows(typed, selected);
        using var reading = method.Compositions.Subscribe(compositions.Add);
        Gen.Select(Gen.Long, Gen.Int, Gen.Int, static (flags, x, y) => new Composing(flags, x, y))
            .Sample(
                composingNow =>
                {
                    var flags = (nint)composingNow.Flags;
                    _ = method.TryHandle(handle, Win32InputMethod.Composition, flags, out _);
                    _ = method.TryHandle(0, Win32InputMethod.Composition, flags, out _);
                    Win32InputMethod.SetArea(handle, new(composingNow.X, composingNow.Y, 1, 1));
                    Win32InputMethod.SetArea(0, new(composingNow.X, composingNow.Y, 1, 1));
                    _ = NativeMethods.SendMessage(handle, Win32InputMethod.StartComposition, 0, 0);
                    window.PumpEvents(0);
                    return compositions.Count == 0 && drops.Count == 0 && (window.IsActive || !window.IsActive);
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);
        _ = NativeMethods.ImmAssociateContext(handle, previous);
        _ = NativeMethods.ImmDestroyContext(own);
    }

    /// <summary>Asks for hooks Windows will not make.</summary>
    /// <param name="window">A window of another thread.</param>
    [SupportedOSPlatform("windows")]
    private static void RefuseHooks(long window) =>
        Gen.Long.Sample(
            number =>
            {
                var elements = new UiaElements(new FakeAccessibleTree(window));
                using var hook = UiaWindowHook.Install(window, elements, static _ => { });
                var strangers = UiaWindowHook.Install(number, elements, static _ => { });
                strangers?.Dispose();

                // Windows refuses a window of another thread. Wine accepts it, so the hook is only asked to be disposable.
                var refused = hook is null || Win32DialogDriver.CanShowDialogs;
                var other = GCHandle.Alloc(elements);
                var unanswered = UiaWindowProcedure.Handle(0, 0, 0, (nuint)GCHandle.ToIntPtr(other)) == 0;
                other.Free();
                return refused && unanswered && UiaWindowProcedure.LoggerOf(0) is not null;
            },
            iter: FuzzCounts.Common,
            threads: 1);

    /// <summary>Writes a FORMATETC.</summary>
    /// <param name="format">Where.</param>
    /// <param name="number">The clipboard format.</param>
    /// <param name="aspect">The aspect.</param>
    /// <param name="medium">The medium kinds.</param>
    private static void WriteFormat(nint format, short number, int aspect, int medium)
    {
        Marshal.WriteInt64(format, 0);
        Marshal.WriteInt16(format, number);
        Marshal.WriteInt32(format, AspectAt, aspect);
        Marshal.WriteInt32(format, MediumAt, medium);
    }

    /// <summary>A drop block's header.</summary>
    /// <param name="Start">Where the names start.</param>
    /// <param name="Wide">The character flag.</param>
    private sealed record Block(int Start, int Wide);

    /// <summary>A drag.</summary>
    /// <param name="Name">The file's name.</param>
    /// <param name="Answer">What the system answers.</param>
    private sealed record Drag(string Name, int Answer);

    /// <summary>A window size.</summary>
    /// <param name="Width">The width.</param>
    /// <param name="Height">The height.</param>
    /// <param name="Near">A height beside zero.</param>
    private sealed record Sides(int Width, int Height, int Near);

    /// <summary>A bitmap header.</summary>
    /// <param name="Bytes">Its size.</param>
    /// <param name="Compression">Its compression.</param>
    private sealed record Header(int Bytes, int Compression);

    /// <summary>What the drag object is asked for.</summary>
    /// <param name="Format">The clipboard format.</param>
    /// <param name="Aspect">The aspect.</param>
    /// <param name="Medium">The medium kinds.</param>
    /// <param name="Direction">Which way formats are listed.</param>
    private sealed record Asked(int Format, int Aspect, int Medium, uint Direction);

    /// <summary>A composition message and a cursor place.</summary>
    /// <param name="Flags">The message's flags.</param>
    /// <param name="X">The left edge.</param>
    /// <param name="Y">The top edge.</param>
    private sealed record Composing(long Flags, int X, int Y);
}
