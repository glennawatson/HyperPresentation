// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using CsCheck;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the answers to an input method that asks for the text around the cursor, over memory laid out as it gives it.</summary>
public sealed class Win32ReconversionTests
{
    /// <summary>The bytes of the buffer offered.</summary>
    private const int BufferBytes = 256;

    /// <summary>The bytes of the structure's numbers.</summary>
    private const int HeaderBytes = 32;

    /// <summary>Where the composed length is.</summary>
    private const int ComposedLengthAt = 16;

    /// <summary>Where the composed offset is.</summary>
    private const int ComposedOffsetAt = 20;

    /// <summary>The text.</summary>
    private const string Text = "abcdef";

    /// <summary>The cursor.</summary>
    private const int Cursor = 4;

    /// <summary>The anchor.</summary>
    private const int Anchor = 2;

    /// <summary>The longest text a property tries.</summary>
    private const int LongestText = 40;

    /// <summary>A number past anything that fits.</summary>
    private const int Wild = 1000;

    /// <summary>Verifies that a field with no words round its cursor is described as empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_OfNoWords_DescribesAnEmptyText()
    {
        var size = Win32Reconversion.Write(0, default, false);

        await Assert.That(size).IsEqualTo(HeaderBytes + sizeof(char));
    }

    /// <summary>The document feed gives the text with nothing to compose again, first its size and then itself.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DocumentFeed_GivesTheSizeThenTheText()
    {
        using var run = new Run(Text, Cursor, Anchor);

        var asked = run.Method.TryAnswer(Win32InputMethod.DocumentFeedRequest, 0, out var size);
        var written = run.Method.TryAnswer(Win32InputMethod.DocumentFeedRequest, run.Buffer, out var same);

        await Assert.That(asked && written).IsTrue();
        await Assert.That((int)size).IsEqualTo(HeaderBytes + ((Text.Length + 1) * sizeof(char)));
        await Assert.That(same).IsEqualTo(size);
        await Assert.That(run.Written()).IsEqualTo(Text);
        await Assert.That(Marshal.ReadInt32(run.Buffer, ComposedLengthAt)).IsEqualTo(0);
        await Assert.That(Marshal.ReadInt32(run.Buffer, ComposedOffsetAt)).IsEqualTo(Cursor * sizeof(char));
    }

    /// <summary>A reconversion offers the selection, and the range the input method confirms is selected.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Reconversion_OffersTheSelectionAndSelectsTheConfirmedRange()
    {
        using var run = new Run(Text, Cursor, Anchor);
        _ = run.Method.TryAnswer(Win32InputMethod.ReconvertRequest, run.Buffer, out _);
        var offered = Marshal.ReadInt32(run.Buffer, ComposedLengthAt);
        Marshal.WriteInt32(run.Buffer, ComposedOffsetAt, sizeof(char));
        Marshal.WriteInt32(run.Buffer, ComposedLengthAt, Cursor);

        var confirmed = run.Method.TryAnswer(Win32InputMethod.ConfirmReconvertRequest, run.Buffer, out var result);

        await Assert.That(offered).IsEqualTo(Cursor - Anchor);
        await Assert.That(confirmed).IsTrue();
        await Assert.That((int)result).IsEqualTo(1);
        await Assert.That(run.Selected.Single()).IsEqualTo(new(1, 1 + Cursor));
    }

    /// <summary>Nothing is answered without a control's text, to an unknown request, into a small buffer, or for a range outside the text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Requests_ThatCannotBeAnswered_AreNot()
    {
        using var run = new Run(Text, Cursor, Anchor);

        var unknown = run.Method.TryAnswer(0, run.Buffer, out _);
        var early = run.Method.TryAnswer(Win32InputMethod.ConfirmReconvertRequest, run.Buffer, out _);
        _ = run.Method.TryAnswer(Win32InputMethod.ReconvertRequest, run.Buffer, out _);
        var nowhere = run.Method.TryAnswer(Win32InputMethod.ConfirmReconvertRequest, 0, out _);
        Marshal.WriteInt32(run.Buffer, ComposedLengthAt, Wild);
        var outside = run.Method.TryAnswer(Win32InputMethod.ConfirmReconvertRequest, run.Buffer, out _);
        Marshal.WriteInt32(run.Buffer, ComposedLengthAt, -1);
        var negative = run.Method.TryAnswer(Win32InputMethod.ConfirmReconvertRequest, run.Buffer, out _);
        Marshal.WriteInt32(run.Buffer, HeaderBytes);
        var small = run.Method.TryAnswer(Win32InputMethod.DocumentFeedRequest, run.Buffer, out _);
        run.Method.Surround(default);
        var untold = run.Method.TryAnswer(Win32InputMethod.DocumentFeedRequest, run.Buffer, out _);

        await Assert.That(unknown || early || nowhere || outside || negative || small || untold).IsFalse();
        await Assert.That(run.Selected).IsEmpty();
    }

    /// <summary>Whatever text, cursor and confirmed range arrive, nothing is written past the buffer and no selection leaves the text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRequest_StaysInside()
    {
        using var run = new Run(Text, Cursor, Anchor);
        var checkedCases = 0;

        Gen.Select(
            Gen.String[0, LongestText],
            Gen.Select(Gen.Int[-Wild, Wild], Gen.Int[-Wild, Wild]),
            Gen.Select(Gen.Int[-Wild, Wild], Gen.Int[-Wild, Wild]),
            Gen.Bool)
            .Sample(
                (text, cursor, range, reconvert) =>
                {
                    checkedCases++;
                    run.Selected.Clear();
                    run.Method.Surround(Told(text, cursor.Item1, cursor.Item2));
                    Marshal.WriteInt32(run.Buffer, BufferBytes);
                    var written = run.Method.TryAnswer(reconvert ? Win32InputMethod.ReconvertRequest : Win32InputMethod.DocumentFeedRequest, run.Buffer, out var size);
                    Marshal.WriteInt32(run.Buffer, ComposedOffsetAt, range.Item1);
                    Marshal.WriteInt32(run.Buffer, ComposedLengthAt, range.Item2);
                    _ = run.Method.TryAnswer(Win32InputMethod.ConfirmReconvertRequest, run.Buffer, out _);
                    return written && size <= BufferBytes && run.Selected.TrueForAll(chosen => chosen.Start >= 0 && chosen.Start <= chosen.End && chosen.End <= text.Length);
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Makes a control's state.</summary>
    /// <param name="text">The text.</param>
    /// <param name="cursor">The cursor.</param>
    /// <param name="anchor">The anchor.</param>
    /// <returns>The state.</returns>
    private static TextInputState Told(string text, int cursor, int anchor) =>
        new(default, TextContentPurpose.Normal, TextContentHints.None) { SurroundingText = text, SurroundingCursor = cursor, SurroundingAnchor = anchor };

    /// <summary>An input method bridge told of a control, the selections it asks for and a buffer to answer into.</summary>
    private sealed class Run : IDisposable
    {
        /// <summary>What is typed.</summary>
        private readonly Signal<TypedCharacter> _typed = new();

        /// <summary>What is chosen to type over.</summary>
        private readonly Signal<SurroundingSelection> _selected = new();

        /// <summary>The watch on the selections.</summary>
        private readonly IDisposable _watch;

        /// <summary>Initializes a new instance of the <see cref="Run"/> class.</summary>
        /// <param name="text">The control's text.</param>
        /// <param name="cursor">The cursor.</param>
        /// <param name="anchor">The anchor.</param>
        internal Run(string text, int cursor, int anchor)
        {
            _watch = _selected.SubscribeSafe(Selected.Add);
            Method = new(_typed, _selected, static (_, _) => null, static _ => -1);
            Method.Surround(Told(text, cursor, anchor));
            Buffer = Marshal.AllocHGlobal(BufferBytes);
            Marshal.WriteInt32(Buffer, BufferBytes);
        }

        /// <summary>Gets the bridge.</summary>
        internal Win32InputMethod Method { get; }

        /// <summary>Gets the selections asked for.</summary>
        internal List<SurroundingSelection> Selected { get; } = [];

        /// <summary>Gets the buffer, whose first number is its size.</summary>
        internal nint Buffer { get; }

        /// <summary>Releases the buffer and the bridge.</summary>
        public void Dispose()
        {
            Marshal.FreeHGlobal(Buffer);
            Method.Dispose();
            _watch.Dispose();
            _typed.Dispose();
            _selected.Dispose();
        }

        /// <summary>Reads the text written after the numbers.</summary>
        /// <returns>The text.</returns>
        internal string Written() => Marshal.PtrToStringUni(Buffer + HeaderBytes)!;
    }
}
