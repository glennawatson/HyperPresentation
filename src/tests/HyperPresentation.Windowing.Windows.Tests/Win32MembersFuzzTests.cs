// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Platform.Windows.Accessibility;
using HyperPresentation.Platform.Windows.Accessibility.Uia;
using HyperPresentation.Platform.Windows.Shell;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Tests.Accessibility;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Fuzz tests of members of the Windows library that no other test names directly.</summary>
[SupportedOSPlatform("windows")]
public sealed class Win32MembersFuzzTests
{
    /// <summary>The longest generated text.</summary>
    private const int ShortText = 8;

    /// <summary>The widest generated side of a frame.</summary>
    private const int Side = 16;

    /// <summary>The size of a bitmap header.</summary>
    private const int BitmapHeader = 40;

    /// <summary>Verifies the clipboard pieces hand on what they are given.</summary>
    [Test]
    public void ClipboardPieces_HandOnWhatTheyAreGiven() =>
        Gen.Select(Gen.UInt, Gen.Byte.Array[0, ShortText], Gen.Long, static (format, data, memory) => new Item(format, data, memory % int.MaxValue))
            .Sample(
                static item =>
                {
                    var held = new Win32ClipboardItem(item.Format, item.Data);
                    var memory = new Win32ClipboardMemory(static (_, bytes) => (nint)bytes, static locked => locked + 1);
                    return held.Format == item.Format && held.Data == item.Data && memory.Lock((nint)item.Address) == (nint)item.Address + 1
                        && memory.Alloc(item.Format, (nuint)item.Data.Length) == item.Data.Length;
                },
                iter: FuzzCounts.Iterations);

    /// <summary>Verifies a bitmap header gives the stride as the width and the height upside down, and file types dispose more than once.</summary>
    [Test]
    public void BitmapHeader_DescribesTheFrame() =>
        Gen.Select(Gen.Int[1, Side], Gen.Int[1, Side], Gen.Int[0, Side], static (width, height, padding) => new Frame(width, height, padding))
            .Sample(
                static frame =>
                {
                    Span<byte> header = stackalloc byte[BitmapHeader];
                    header.Fill(byte.MaxValue);
                    Win32Cursors.WriteBitmapHeader(header, new(frame.Width, frame.Height), (frame.Width + frame.Padding) * sizeof(uint));
                    var types = new FileTypes();
                    types.Dispose();
                    types.Dispose();
                    return BitConverter.ToInt32(header) == BitmapHeader && BitConverter.ToInt32(header[sizeof(int)..]) == frame.Width + frame.Padding
                        && BitConverter.ToInt32(header[(sizeof(int) + sizeof(int))..]) == -frame.Height;
                },
                iter: FuzzCounts.Iterations);

    /// <summary>Verifies the elements keep their tree and logger, and the small accessibility pieces answer as they should.</summary>
    [Test]
    public void AccessibilityPieces_AnswerAsAsked()
    {
        var tree = new ScriptedAccessibleTree();
        var logger = new RecordingLogger();
        var node = tree.Get(ScriptedAccessibleTree.ButtonId)!;

        Gen.Select(Gen.Int[0, Side], Gen.String[0, ShortText], Gen.Double, Gen.Long, static (pick, action, number, window) => new Asked(pick, action, number, window))
            .Sample(
                asked =>
                {
                    var elements = new UiaElements(tree, logger);
                    var action = asked.Pick < node.Actions.Length ? node.Actions[asked.Pick] : asked.Action;
                    var rect = new UiaRect(asked.Number, asked.Number + 1, asked.Pick, asked.Pick + 1);
                    using var subscription = new MemoryStream();
                    using var flush = new MemoryStream();
                    UiaEvents.Gather(null);
                    UiaEvents.Stop(subscription, flush);
                    UiaEvents.Stop(null, null);
                    return elements.Tree == tree && elements.Logger == logger && UiaPatterns.IndexOf(node, action) == Array.IndexOf(node.Actions, action)
                        && Same(rect.Left, asked.Number) && Same(rect.Top, asked.Number + 1) && Same(rect.Width, asked.Pick) && Same(rect.Height, asked.Pick + 1)
                        && !subscription.CanRead && !flush.CanRead;
                },
                iter: FuzzCounts.Iterations);
    }

    /// <summary>Verifies a bridge made with a logger never answers a request itself, and a server starts and stops over any tree.</summary>
    [Test]
    public void ABridgeAndAServer_StartAndStop() =>
        Gen.Select(Gen.Long, Gen.Long, Gen.Bool, static (window, request, attach) => new Request(window, request, attach))
            .Sample(
                static request =>
                {
                    var logger = new RecordingLogger();
                    using var bridge = new UiaAccessibilityBridge(logger);
                    IWin32AccessibilityBridge[] asked = [bridge];
                    if (request.Attach)
                    {
                        bridge.Attach(new ScriptedAccessibleTree());
                    }

                    // No window has the handle 0, so nothing is subclassed.
                    asked[0].AttachWindow(0);
                    var answered = asked[0].TryAnswerGetObject((nint)request.Window, (nuint)request.Value, (nint)request.Value, out var result);
                    using var server = WindowsAccessibilityServer.Start(new ScriptedAccessibleTree(), logger);
                    return !answered && result == 0 && server is not null;
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);

    /// <summary>Verifies a window takes a frame of any shape, and the calls other tests only make through its interface.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AWindow_TakesItsOwnCalls()
    {
        using var gate = await ClipboardGate.EnterAsync();
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        _ = window.SetClipboardImage(new(Side, Side, new byte[Side * Side * ClipboardImage.BytesPerPixel]), CancellationToken.None);

        Gen.Select(Gen.Int[0, Side], Gen.Int[0, Side], Gen.Int[0, Side * Side * sizeof(uint)], static (width, height, length) => new Frame(width, height, length))
            .Sample(
                frame =>
                {
                    window.Present(new byte[frame.Padding], new(frame.Width, frame.Height), frame.Width * sizeof(uint));
                    window.SetTextInputArea(new(frame.Width, frame.Height, 1, frame.Height));
                    return !window.StartFileDrag([]) && !window.IsFullScreen;
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);
    }

    /// <summary>Compares two numbers bit for bit.</summary>
    /// <param name="left">One.</param>
    /// <param name="right">The other.</param>
    /// <returns><see langword="true"/> when they are the same.</returns>
    private static bool Same(double left, double right) => BitConverter.DoubleToInt64Bits(left) == BitConverter.DoubleToInt64Bits(right);

    /// <summary>A clipboard item.</summary>
    /// <param name="Format">Its format.</param>
    /// <param name="Data">Its bytes.</param>
    /// <param name="Address">A memory address.</param>
    private sealed record Item(uint Format, byte[] Data, long Address);

    /// <summary>A frame's shape.</summary>
    /// <param name="Width">Its width.</param>
    /// <param name="Height">Its height.</param>
    /// <param name="Padding">The extra pixels of each row, or the bytes of the frame.</param>
    private sealed record Frame(int Width, int Height, int Padding);

    /// <summary>What accessibility is asked.</summary>
    /// <param name="Pick">A place.</param>
    /// <param name="Action">An action name.</param>
    /// <param name="Number">A coordinate.</param>
    /// <param name="Window">A window.</param>
    private sealed record Asked(int Pick, string Action, double Number, long Window);

    /// <summary>A request for an object.</summary>
    /// <param name="Window">The window.</param>
    /// <param name="Value">Its values.</param>
    /// <param name="Attach">Whether a tree is attached first.</param>
    private sealed record Request(long Window, long Value, bool Attach);
}
