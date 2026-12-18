// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Text;
using CsCheck;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the preedit callbacks of the X input method, called through their native addresses with structures laid out as Xlib lays them out.</summary>
public sealed class X11PreeditTests
{
    /// <summary>The XIMCaretDirection that moves forward.</summary>
    private const int Forward = 0;

    /// <summary>The longest text a draw is given.</summary>
    private const int ShortText = 8;

    /// <summary>The first number that is half of a pair and no character.</summary>
    private const int FirstSurrogate = 0xD800;

    /// <summary>The XIMCaretDirection that moves back.</summary>
    private const int Backward = 1;

    /// <summary>The XIMCaretDirection that moves to the start.</summary>
    private const int Start = 8;

    /// <summary>The XIMCaretDirection that moves to the end.</summary>
    private const int End = 9;

    /// <summary>The XIMCaretDirection that names a place.</summary>
    private const int Absolute = 10;

    /// <summary>The XIMCaretDirection that does not move.</summary>
    private const int DontChange = 11;

    /// <summary>The longest run of calls and text a fuzz case makes.</summary>
    private const int Longest = 6;

    /// <summary>The range of places a fuzz case names, either side of the text.</summary>
    private const int Places = 10;

    /// <summary>Verifies drawing inserts and replaces characters, and the cursor is counted in UTF-16 code units.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Draw_ReplacesCharacters_AndPlacesTheCursor()
    {
        using var run = new Run();

        run.Start();
        run.Draw(new(0, 0, 0), "a\U0001F600b", 1 + 1);
        run.Draw(new(1, 1, 1), "c", 1);
        run.Done();

        await Assert.That(run.Texts).IsEqualTo("a\U0001F600b@3|acb@1|@-1");
    }

    /// <summary>Verifies wide text is read, a draw with no string keeps the text, and no text removes it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Draw_ReadsWideText_AndRemoves()
    {
        using var run = new Run();

        run.DrawWide(new(0, 0, 0), [0x4F60, 0x597D], 1 + 1);
        run.DrawFeedbackOnly(1);
        run.Remove(new(0, 0, 1), 0);
        run.Remove(new(0, 0, 1), 0);
        run.DrawNull();

        await Assert.That(run.Texts).IsEqualTo("你好@2|你好@1|好@0|@-1");
    }

    /// <summary>Verifies the caret moves as each direction says and is written back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Caret_MovesByDirection_AndIsWrittenBack()
    {
        using var run = new Run();
        run.Draw(new(0, 0, 0), "abc", 0);

        var places = new[]
        {
            run.Caret(Forward, 0),
            run.Caret(End, 0),
            run.Caret(Forward, 0),
            run.Caret(Backward, 0),
            run.Caret(Start, 0),
            run.Caret(Absolute, 1 + 1),
            run.Caret(DontChange, 0),
        };
        run.Publish();

        await Assert.That(string.Join(',', places)).IsEqualTo("1,3,3,2,0,2,2");
        await Assert.That(run.Texts).IsEqualTo("abc@0|abc@1|abc@3|abc@2|abc@0|abc@2");
    }

    /// <summary>Verifies any run of callbacks with any places keeps the cursor inside the text and never throws.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRunOfCallbacks_KeepsTheCursorInsideTheText()
    {
        var checkedCases = 0;
        var place = Gen.Int[-Places, Places];
        Gen.Select(Gen.Int[0, Longest], place, place, place, Gen.String[0, Longest]).Array[0, Longest].Sample(
            steps =>
            {
                checkedCases++;
                using var run = new Run();
                foreach (var (kind, first, length, caret, text) in steps)
                {
                    run.Step(kind, new(caret, first, length), text);
                }

                run.Done();
                return run.Sound;
            },
            iter: FuzzCounts.Iterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies a window falls back to the input method's own drawing when the server offers no callback style, and still opens it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Window_WithNoCallbackStyle_LetsTheMethodDraw()
    {
        using var harness = await X11WindowHarness.StartAsync();
        using var method = new X11InputMethod(harness.Peer.Display, harness.Peer.Window);
        List<TextComposition> published = [];
        using var watch = method.Compositions.SubscribeSafe(published.Add);

        method.PublishComposition();

        // The test server has no input method of its own, so Xlib's local one opens, which offers no callbacks.
        await Assert.That(method.DrawsInWindow).IsFalse();
        await Assert.That(published.Count).IsEqualTo(0);
        await Assert.That(harness.Settle()).IsTrue();
    }

    /// <summary>Verifies no more characters are taken from a text than it says it holds, and none from a text with no string.</summary>
    [Test]
    public void Draw_ATextThatLiesAboutItsLength_TakesNoMoreThanItSays() =>
        Gen.Select(Gen.String[Gen.Char['a', 'z'], 0, ShortText], Gen.Int[0, ShortText], Gen.Bool, static (text, count, given) => new Claim(given ? text : null, count))
            .Sample(
                static claim =>
                {
                    using var run = new Run();
                    run.Start();
                    run.DrawSaying(claim.Text, claim.Count);
                    var expected = claim.Text is null ? string.Empty : claim.Text[..Math.Min(claim.Count, claim.Text.Length)];
                    return expected.Length == 0 ? run.Texts.Length == 0 : run.Texts.StartsWith($"{expected}@", StringComparison.Ordinal);
                },
                iter: FuzzCounts.Iterations,
                threads: 1);

    /// <summary>Verifies a number that is no character is drawn as the replacement character.</summary>
    [Test]
    public void Draw_WideNumbers_AreCharactersOrReplaced() =>
        Gen.OneOf(Gen.Int['a', 'z'], Gen.Int[FirstSurrogate, FirstSurrogate + ShortText], Gen.Const(-1))
            .Sample(
                static value =>
                {
                    using var run = new Run();
                    run.Start();
                    run.DrawWide(new(0, 0, 0), [value], 0);
                    run.Publish();
                    var expected = Rune.IsValid(value) ? new Rune(value) : Rune.ReplacementChar;
                    return run.Texts.StartsWith($"{expected}@", StringComparison.Ordinal);
                },
                iter: FuzzCounts.Iterations,
                threads: 1);

    /// <summary>The numbers of a draw callback.</summary>
    /// <param name="Caret">The caret.</param>
    /// <param name="First">The first character changed.</param>
    /// <param name="Length">The number changed.</param>
    private readonly record struct Change(int Caret, int First, int Length);

    /// <summary>A preedit, its native callbacks and what it published.</summary>
    private sealed class Run : IDisposable
    {
        /// <summary>The offset of the first changed character in XIMPreeditDrawCallbackStruct.</summary>
        private const int FirstOffset = 4;

        /// <summary>The offset of the changed length.</summary>
        private const int LengthOffset = 8;

        /// <summary>The offset of the XIMText pointer.</summary>
        private const int TextOffset = 16;

        /// <summary>The size of XIMPreeditDrawCallbackStruct.</summary>
        private const int DrawSize = 24;

        /// <summary>The offset of the encoding flag in XIMText.</summary>
        private const int WideOffset = 16;

        /// <summary>The offset of the string pointer in XIMText.</summary>
        private const int StringOffset = 24;

        /// <summary>The size of XIMText.</summary>
        private const int XimTextSize = 32;

        /// <summary>The size of XIMPreeditCaretCallbackStruct.</summary>
        private const int CaretSize = 12;

        /// <summary>The preedit.</summary>
        private readonly X11Preedit _preedit = new();

        /// <summary>The client data.</summary>
        private readonly GCHandle<X11Preedit> _handle;

        /// <summary>The subscription.</summary>
        private readonly IDisposable _watch;

        /// <summary>What was published.</summary>
        private readonly List<TextComposition> _published = [];

        /// <summary>Initializes a new instance of the <see cref="Run"/> class.</summary>
        internal Run()
        {
            _handle = new(_preedit);
            _watch = _preedit.Compositions.SubscribeSafe(_published.Add);
        }

        /// <summary>The preedit start callback.</summary>
        /// <param name="context">The context.</param>
        /// <param name="client">The client data.</param>
        /// <param name="data">The call data.</param>
        /// <returns>The longest preedit.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int StartCall(nint context, nint client, nint data);

        /// <summary>The other preedit callbacks.</summary>
        /// <param name="context">The context.</param>
        /// <param name="client">The client data.</param>
        /// <param name="data">The call data.</param>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void Call(nint context, nint client, nint data);

        /// <summary>Gets what was published, each as its text and cursor.</summary>
        internal string Texts => string.Join('|', _published.Select(static c => $"{c.Text}@{c.CursorStart}"));

        /// <summary>Gets a value indicating whether every composition had its cursor inside its text and the last was empty.</summary>
        internal bool Sound =>
            _published.TrueForAll(static c => c.Text.Length == 0 || (c.CursorStart >= 0 && c.CursorStart <= c.Text.Length))
            && (_published.Count == 0 || _published[^1].Text.Length == 0);

        /// <inheritdoc/>
        public void Dispose()
        {
            _watch.Dispose();
            _handle.Dispose();
            _preedit.Dispose();
        }

        /// <summary>Publishes what changed.</summary>
        internal void Publish() => _preedit.Publish();

        /// <summary>Calls the start callback.</summary>
        internal void Start()
        {
            _ = Marshal.GetDelegateForFunctionPointer<StartCall>(X11PreeditCallbacks.StartAddress())(0, Client(), 0);
            Publish();
        }

        /// <summary>Calls the done callback.</summary>
        internal void Done() => Invoke(X11PreeditCallbacks.DoneAddress(), 0);

        /// <summary>Draws multibyte text.</summary>
        /// <param name="change">The numbers.</param>
        /// <param name="text">The text.</param>
        /// <param name="caret">The caret.</param>
        internal void Draw(Change change, string text, int caret)
        {
            var characters = Marshal.StringToCoTaskMemUTF8(text);
            Draw(change with { Caret = caret }, text.EnumerateRunes().Count(), false, characters);
            Marshal.FreeCoTaskMem(characters);
        }

        /// <summary>Draws multibyte text that says it holds a number of characters, whatever it really holds.</summary>
        /// <param name="text">The text, or null to give no string at all.</param>
        /// <param name="count">The number of characters it says it holds.</param>
        internal void DrawSaying(string? text, int count)
        {
            var characters = Marshal.StringToCoTaskMemUTF8(text);
            Draw(new(0, 0, 0), count, false, characters);
            Marshal.FreeCoTaskMem(characters);
            Publish();
        }

        /// <summary>Draws wide text.</summary>
        /// <param name="change">The numbers.</param>
        /// <param name="values">The scalar values.</param>
        /// <param name="caret">The caret.</param>
        internal void DrawWide(Change change, int[] values, int caret)
        {
            var characters = Marshal.AllocHGlobal((values.Length + 1) * sizeof(int));
            Marshal.Copy(values, 0, characters, values.Length);
            Draw(change with { Caret = caret }, values.Length, true, characters);
            Marshal.FreeHGlobal(characters);
        }

        /// <summary>Draws a change of looks only: a text with no string.</summary>
        /// <param name="caret">The caret.</param>
        internal void DrawFeedbackOnly(int caret) => Draw(new(caret, 0, 1), 1, false, 0);

        /// <summary>Removes characters: no text.</summary>
        /// <param name="change">The numbers.</param>
        /// <param name="caret">The caret.</param>
        internal void Remove(Change change, int caret)
        {
            var data = DrawData(change with { Caret = caret }, 0);
            Invoke(X11PreeditCallbacks.DrawAddress(), data);
            Marshal.FreeHGlobal(data);
        }

        /// <summary>Calls the draw and caret callbacks with no data.</summary>
        internal void DrawNull()
        {
            Invoke(X11PreeditCallbacks.DrawAddress(), 0);
            Invoke(X11PreeditCallbacks.CaretAddress(), 0);
        }

        /// <summary>Calls the caret callback.</summary>
        /// <param name="direction">The direction.</param>
        /// <param name="position">The place.</param>
        /// <returns>The place written back.</returns>
        internal int Caret(int direction, int position)
        {
            var data = Marshal.AllocHGlobal(CaretSize);
            Marshal.WriteInt32(data, position);
            Marshal.WriteInt32(data, sizeof(int), direction);
            Marshal.WriteInt32(data, sizeof(int) + sizeof(int), 0);
            Invoke(X11PreeditCallbacks.CaretAddress(), data);
            var written = Marshal.ReadInt32(data);
            Marshal.FreeHGlobal(data);
            return written;
        }

        /// <summary>Takes one step of a fuzz case.</summary>
        /// <param name="kind">Which callback.</param>
        /// <param name="change">The numbers.</param>
        /// <param name="text">The text.</param>
        internal void Step(int kind, Change change, string text)
        {
            switch (kind)
            {
                case 0:
                {
                    Start();
                    break;
                }

                case 1:
                {
                    Done();
                    break;
                }

                case 1 + 1:
                {
                    Remove(change, change.Caret);
                    break;
                }

                case 1 + 1 + 1:
                {
                    _ = Caret(change.First + Places, change.Caret);
                    Publish();
                    break;
                }

                default:
                {
                    Draw(change, text, change.Caret);
                    break;
                }
            }
        }

        /// <summary>Makes an XIMPreeditDrawCallbackStruct.</summary>
        /// <param name="change">The numbers.</param>
        /// <param name="text">The XIMText, or 0.</param>
        /// <returns>The structure, which the caller frees.</returns>
        private static nint DrawData(Change change, nint text)
        {
            var data = Marshal.AllocHGlobal(DrawSize);
            Marshal.WriteInt32(data, change.Caret);
            Marshal.WriteInt32(data, FirstOffset, change.First);
            Marshal.WriteInt32(data, LengthOffset, change.Length);
            Marshal.WriteIntPtr(data, TextOffset, text);
            return data;
        }

        /// <summary>Gets the client data of the callbacks.</summary>
        /// <returns>The data.</returns>
        private nint Client() => GCHandle<X11Preedit>.ToIntPtr(_handle);

        /// <summary>Calls a callback and publishes what it changed, as the window does.</summary>
        /// <param name="address">The callback.</param>
        /// <param name="data">The call data.</param>
        private void Invoke(nint address, nint data)
        {
            Marshal.GetDelegateForFunctionPointer<Call>(address)(0, Client(), data);
            Publish();
        }

        /// <summary>Draws with an XIMText.</summary>
        /// <param name="change">The numbers.</param>
        /// <param name="count">The number of characters.</param>
        /// <param name="wide">Whether they are wide characters.</param>
        /// <param name="characters">The string, or 0.</param>
        private void Draw(Change change, int count, bool wide, nint characters)
        {
            var text = Marshal.AllocHGlobal(XimTextSize);
            Marshal.WriteInt64(text, 0);
            Marshal.WriteInt16(text, (short)count);
            Marshal.WriteInt32(text, WideOffset, wide ? 1 : 0);
            Marshal.WriteIntPtr(text, StringOffset, characters);
            var data = DrawData(change, text);
            Invoke(X11PreeditCallbacks.DrawAddress(), data);
            Marshal.FreeHGlobal(data);
            Marshal.FreeHGlobal(text);
        }
    }

    /// <summary>A text and the number of characters it says it holds.</summary>
    /// <param name="Text">The text, or null when no string is given.</param>
    /// <param name="Count">The number said.</param>
    private sealed record Claim(string? Text, int Count);
}
