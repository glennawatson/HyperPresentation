// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.Windows.Accessibility;
using HyperPresentation.Platform.Windows.Accessibility.Uia;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Fuzz tests of the Windows values and readers that work on bytes and messages, with no window.</summary>
public sealed class Win32ValuesFuzzTests
{
    /// <summary>The largest side of a generated picture.</summary>
    private const int LargestSide = 16;

    /// <summary>The bytes of a bitmap file's own header.</summary>
    private const int FileHeader = 14;

    /// <summary>The bytes at the start of a picture's header that are damaged.</summary>
    private const int HeaderBytes = 40;

    /// <summary>The flag of a composition message that carries the text being typed.</summary>
    private const int CompositionFlag = 0x0008;

    /// <summary>The flag of a composition message that carries finished text.</summary>
    private const int ResultFlag = 0x0800;

    /// <summary>The bit that asks the system to show its own composition window.</summary>
    private const long ShowCompositionWindow = 0x80000000L;

    /// <summary>Verifies a picture written as a clipboard bitmap reads back with the same colours.</summary>
    /// <param name="cancellationToken">Cancels the decode.</param>
    [Test]
    public void Dib_OfAnyPicture_ReadsBackItsColours(CancellationToken cancellationToken) =>
        Gen.Select(Gen.Int[1, LargestSide], Gen.Int[1, LargestSide], Gen.Byte, Gen.Byte, Gen.Byte, static (width, height, red, green, blue) => new Picture(width, height, red, green, blue))
            .Sample(
                picture =>
                {
                    var rgba = picture.Pixels();
                    var file = Win32Dib.ToBmp(Win32Dib.FromImage(new(picture.Width, picture.Height, rgba)));
                    var read = file is null ? null : ClipboardPictures.FromEncoded(file, cancellationToken);
                    return read is not null && read.Width == picture.Width && read.Height == picture.Height && SameColours(rgba, read.Rgba.Span);
                },
                iter: FuzzCounts.CostlyIterations);

    /// <summary>Verifies a clipboard bitmap another program damaged pastes as a picture or as nothing, and never fails.</summary>
    /// <param name="cancellationToken">Cancels the decode.</param>
    [Test]
    public void Dib_Damaged_IsAPictureOrNothing(CancellationToken cancellationToken)
    {
        var whole = Win32Dib.FromImage(new(LargestSide, LargestSide, new byte[LargestSide * LargestSide * ClipboardImage.BytesPerPixel]));
        var changes = Gen.Select(Gen.Int[0, HeaderBytes - 1], Gen.Byte, static (at, value) => new Change(at, value)).Array[1, 6];
        Gen.Select(changes, Gen.Int[0, whole.Length], static (edits, length) => new Damage(edits, length))
            .Sample(
                damage =>
                {
                    var bytes = whole.AsSpan(0, damage.Length).ToArray();
                    foreach (var change in damage.Changes)
                    {
                        if (change.At < bytes.Length)
                        {
                            bytes[change.At] = change.Value;
                        }
                    }

                    if (Win32Dib.ToBmp(bytes) is not { } file)
                    {
                        return true;
                    }

                    _ = ClipboardPictures.FromEncoded(file, cancellationToken);
                    return file.Length == FileHeader + bytes.Length && file.AsSpan(FileHeader).SequenceEqual(bytes);
                },
                iter: FuzzCounts.Iterations);
    }

    /// <summary>Verifies a list of files reads back as it was written, and any bytes at all read as a list of names.</summary>
    [Test]
    public void DropFiles_RoundTrip_AndReadAnyBytes()
    {
        Gen.String[Gen.Char['a', 'z'], 1, LargestSide].Array[0, 6].Sample(
            static paths => Win32DropFiles.Read(Win32DropFiles.Build(paths)).AsSpan().SequenceEqual(paths),
            iter: FuzzCounts.Iterations);

        Gen.Byte.Array[0, 96].Sample(
            static bytes => Array.TrueForAll(Win32DropFiles.Read(bytes), static path => path.Length > 0 && !path.Contains('\0')),
            iter: FuzzCounts.Iterations);
    }

    /// <summary>Verifies the input method reports compositions whose cursor lies in their text and never ends the same composition twice.</summary>
    [Test]
    public void InputMethod_AnyMessages_ReportsWellFormedCompositions()
    {
        var message = Gen.OneOf(Win32InputMethod.StartComposition, Win32InputMethod.EndComposition, Win32InputMethod.Composition, Win32InputMethod.SetContext, 0U);
        var flags = Gen.OneOf(0L, CompositionFlag, ResultFlag, CompositionFlag | ResultFlag, ShowCompositionWindow, -1L);
        Gen.Select(message, flags, FuzzValues.Text, FuzzValues.Int, static (number, bits, text, cursor) => new Step(number, bits, text, cursor))
            .Array[1, 12]
            .Sample(RunInput, iter: FuzzCounts.Iterations);
    }

    /// <summary>Verifies any number a message box gives back is one of the answers its buttons allow.</summary>
    [Test]
    public void MessageBox_AnyChoice_IsAnAnswer() =>
        Gen.Select(FuzzValues.Int, FuzzValues.Int, FuzzValues.Text, static (chosen, buttons, text) => new Choice(chosen, buttons, text ?? string.Empty))
            .Sample(
                static choice => Enum.IsDefined(Win32MessageBox.ResultOf(choice.Chosen, new(choice.Text, choice.Text, MessageKind.Information, (MessageButtons)choice.Buttons))),
                iter: FuzzCounts.Iterations);

    /// <summary>Verifies the automation values an element reports follow its states and its bounds.</summary>
    [Test]
    public void Elements_ReportWhatTheirNodeSays() =>
        Gen.Select(Gen.Int, FuzzValues.Int, FuzzValues.Int, FuzzValues.Int, FuzzValues.Int, static (states, x, y, width, height) => new Shape(states, x, y, width, height))
            .Sample(CheckElement, iter: FuzzCounts.Iterations);

    /// <summary>Verifies the two automation errors keep their codes, however often they are made.</summary>
    [Test]
    public void Errors_KeepTheirCodes() =>
        Gen.Bool.Sample(
            static gone =>
            {
                var error = gone ? UiaErrors.ElementGone() : UiaErrors.Unsupported();
                return error.HResult == unchecked((int)(gone ? 0x80040201 : 0x80040204));
            },
            iter: FuzzCounts.CostlyIterations);

    /// <summary>Verifies the bridge leaves every request for the window's object to the server, whatever the request holds.</summary>
    [Test]
    public void Bridge_AnyRequest_IsLeftAlone() =>
        LeaveRequests();

    /// <summary>Asks a bridge to answer any request.</summary>
    [SupportedOSPlatform("windows")]
    private static void LeaveRequests()
    {
        using var bridge = new UiaAccessibilityBridge();
        Gen.Select(Gen.Long, Gen.Long, Gen.Long, static (window, primary, secondary) => new Request(window, primary, secondary))
            .Sample(
                request =>
                {
                    bridge.AttachWindow(request.Window);
                    return !bridge.TryAnswerGetObject(request.Window, (nuint)(ulong)request.Primary, (nint)request.Secondary, out var result) && result == 0;
                },
                iter: FuzzCounts.Iterations,
                threads: 1);
    }

    /// <summary>Checks one element against its node.</summary>
    /// <param name="shape">The node's states and bounds.</param>
    /// <returns><see langword="true"/> when the element agrees.</returns>
    [SupportedOSPlatform("windows")]
    private static bool CheckElement(Shape shape)
    {
        var states = (AccessibleStates)shape.States;
        var element = new UiaElements(new OneNodeTree(states, new(shape.X, shape.Y, shape.Width, shape.Height))).Get(1);
        element.GetToggleState(out var toggle);
        element.GetExpandCollapseState(out var expand);
        var expected = (states & AccessibleStates.Checked) != 0 ? ToggleState.On : ToggleState.Off;
        var open = (states & AccessibleStates.Expanded) != 0 ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;
        element.GetSupportedTextSelection(out var selection);
        return toggle == ((states & AccessibleStates.Indeterminate) != 0 ? ToggleState.Indeterminate : expected)
            && expand == ((states & AccessibleStates.Expandable) != 0 ? open : ExpandCollapseState.LeafNode)
            && selection == SupportedTextSelection.Single
            && element.GetBoundingRectangle() == new UiaRect(shape.X, shape.Y, shape.Width, shape.Height);
    }

    /// <summary>Gives an input method a run of messages and checks what it reports.</summary>
    /// <param name="steps">The messages.</param>
    /// <returns><see langword="true"/> when every report is well formed.</returns>
    private static bool RunInput(Step[] steps)
    {
        var current = steps[0];
        using var typed = new Signal<TypedCharacter>();
        using var selected = new Signal<SurroundingSelection>();
        using var method = new Win32InputMethod(typed, selected, (_, _) => current.Text, _ => current.Cursor);
        List<TextComposition> reported = [];
        using var subscription = method.Compositions.Subscribe(reported.Add);
        foreach (var step in steps)
        {
            current = step;
            var secondary = (nint)step.Flags;
            _ = method.TryHandle(0, step.Message, secondary, out var forward);
            var expected = step.Message == Win32InputMethod.SetContext ? (nint)(secondary & ~ShowCompositionWindow) : secondary;
            if (forward != expected)
            {
                return false;
            }
        }

        var open = false;
        foreach (var composition in reported)
        {
            var ends = composition.Text.Length == 0;
            if ((ends && !open) || composition.CursorStart < -1 || composition.CursorStart > composition.Text.Length)
            {
                return false;
            }

            open = !ends;
        }

        return true;
    }

    /// <summary>Compares the colours of two pictures, leaving out how opaque each pixel is.</summary>
    /// <param name="expected">The colours written.</param>
    /// <param name="actual">The colours read.</param>
    /// <returns><see langword="true"/> when they match.</returns>
    private static bool SameColours(ReadOnlySpan<byte> expected, ReadOnlySpan<byte> actual)
    {
        for (var at = 0; at < expected.Length; at += ClipboardImage.BytesPerPixel)
        {
            if (!expected.Slice(at, ClipboardImage.BytesPerPixel - 1).SequenceEqual(actual.Slice(at, ClipboardImage.BytesPerPixel - 1)))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>A tree of one element that carries text.</summary>
    /// <param name="states">The element's states.</param>
    /// <param name="bounds">The element's bounds.</param>
    private sealed class OneNodeTree(AccessibleStates states, AccessibleBounds bounds) : IAccessibleTree
    {
        /// <inheritdoc/>
        public int RootId => 1;

        /// <inheritdoc/>
        public int FocusedId => 1;

        /// <inheritdoc/>
        public IObservable<AccessibleChange> Changes { get; } = new Signal<AccessibleChange>();

        /// <inheritdoc/>
        public AccessibleNode? Get(int id) =>
            new(id, -1, AccessibleRole.Paragraph, string.Empty, string.Empty, states, bounds, [], 0, 0, 0, string.Empty, [], new("text", 0, -1, -1), 0);

        /// <inheritdoc/>
        public int HitTest(int x, int y) => -1;

        /// <inheritdoc/>
        public bool DoAction(int id, int action) => false;

        /// <inheritdoc/>
        public bool Focus(int id) => false;

        /// <inheritdoc/>
        public bool SetCaret(int id, int offset) => false;
    }

    /// <summary>A picture of one colour that shades along its bytes.</summary>
    /// <param name="Width">The width.</param>
    /// <param name="Height">The height.</param>
    /// <param name="Red">The red of the first pixel.</param>
    /// <param name="Green">The green of the first pixel.</param>
    /// <param name="Blue">The blue of the first pixel.</param>
    private sealed record Picture(int Width, int Height, byte Red, byte Green, byte Blue)
    {
        /// <summary>Gets the pixels, opaque and each different from its neighbour.</summary>
        /// <returns>The pixels as RGBA bytes.</returns>
        public byte[] Pixels()
        {
            var pixels = new byte[Width * Height * ClipboardImage.BytesPerPixel];
            for (var at = 0; at < pixels.Length; at += ClipboardImage.BytesPerPixel)
            {
                var shade = at / ClipboardImage.BytesPerPixel;
                pixels[at] = (byte)(Red + shade);
                pixels[at + 1] = (byte)(Green + shade);
                pixels[at + 1 + 1] = (byte)(Blue + shade);
                pixels[at + ClipboardImage.BytesPerPixel - 1] = byte.MaxValue;
            }

            return pixels;
        }
    }

    /// <summary>One byte of a picture changed.</summary>
    /// <param name="At">Where.</param>
    /// <param name="Value">The new value.</param>
    private sealed record Change(int At, byte Value);

    /// <summary>The damage done to a picture.</summary>
    /// <param name="Changes">The bytes changed.</param>
    /// <param name="Length">The bytes kept.</param>
    private sealed record Damage(Change[] Changes, int Length);

    /// <summary>One message for the input method.</summary>
    /// <param name="Message">The message number.</param>
    /// <param name="Flags">The second parameter.</param>
    /// <param name="Text">The text the system would give.</param>
    /// <param name="Cursor">The cursor the system would give.</param>
    private sealed record Step(uint Message, long Flags, string? Text, int Cursor);

    /// <summary>What a message box gave back.</summary>
    /// <param name="Chosen">The number of the button.</param>
    /// <param name="Buttons">The buttons asked for.</param>
    /// <param name="Text">The title and message.</param>
    private sealed record Choice(int Chosen, int Buttons, string Text);

    /// <summary>An element's states and bounds.</summary>
    /// <param name="States">The states.</param>
    /// <param name="X">The left edge.</param>
    /// <param name="Y">The top edge.</param>
    /// <param name="Width">The width.</param>
    /// <param name="Height">The height.</param>
    private sealed record Shape(int States, int X, int Y, int Width, int Height);

    /// <summary>A request for a window's object.</summary>
    /// <param name="Window">The window.</param>
    /// <param name="Primary">The first parameter.</param>
    /// <param name="Secondary">The second parameter.</param>
    private sealed record Request(long Window, long Primary, long Secondary);
}
