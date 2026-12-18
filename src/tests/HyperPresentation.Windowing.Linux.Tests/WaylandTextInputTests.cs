// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the window against a compositor that offers the zwp_text_input_v3 protocol: what the window asks for, and how it shows and types what the input method sends.</summary>
public sealed class WaylandTextInputTests
{
    /// <summary>The request that enables the text input.</summary>
    private const string EnableRequest = "zwp_text_input_v3.enable";

    /// <summary>The request that disables the text input.</summary>
    private const string DisableRequest = "zwp_text_input_v3.disable";

    /// <summary>The request that sets the text cursor's rectangle.</summary>
    private const string RectangleRequest = "zwp_text_input_v3.set_cursor_rectangle";

    /// <summary>The request that applies the others.</summary>
    private const string CommitRequest = "zwp_text_input_v3.commit";

    /// <summary>The request that says what the text is for.</summary>
    private const string ContentRequest = "zwp_text_input_v3.set_content_type";

    /// <summary>The surrounding text request\x27s recorded name.</summary>
    private const string SurroundingRequest = "zwp_text_input_v3.set_surrounding_text";

    /// <summary>The change cause request\x27s recorded name.</summary>
    private const string CauseRequest = "zwp_text_input_v3.set_text_change_cause";

    /// <summary>The request that asks for the on-screen keyboard.</summary>
    private const string ShowRequest = "zwp_text_input_v3.show_input_panel";

    /// <summary>The request that puts the on-screen keyboard away.</summary>
    private const string HideRequest = "zwp_text_input_v3.hide_input_panel";

    /// <summary>The request that applies what was told of the surface.</summary>
    private const string SurfaceCommitRequest = "wl_surface.commit";

    /// <summary>A text longer than the protocol takes.</summary>
    private const int LongText = 10_000;

    /// <summary>The most bytes of surrounding text the protocol takes.</summary>
    private const int ProtocolBytes = 4000;

    /// <summary>The bytes of the emoji and of the character before it.</summary>
    private const int BytesToAnchor = 1;

    /// <summary>The bytes of the emoji.</summary>
    private const uint EmojiBytes = 4;

    /// <summary>The UTF-16 characters of the emoji.</summary>
    private const int EmojiUnits = 2;

    /// <summary>A text with a character that is two UTF-16 units and four UTF-8 bytes.</summary>
    private const string AstralText = "a\U0001F600b";

    /// <summary>The cursor place in bytes that falls after the astral character.</summary>
    private const int AfterAstralBytes = 5;

    /// <summary>The cursor place in UTF-16 units that falls after the astral character.</summary>
    private const int AfterAstralUnits = 3;

    /// <summary>The longest text the fuzz tests build.</summary>
    private const int LongestText = 12;

    /// <summary>The most places the fuzz test offers, in bytes.</summary>
    private const int MostBytes = 60;

    /// <summary>A count of two, for requests, events and bytes the tests expect.</summary>
    private const int TwoRequests = 2;

    /// <summary>The step that sends enter.</summary>
    private const int StepEnter = 0;

    /// <summary>The step that sends leave.</summary>
    private const int StepLeave = 1;

    /// <summary>The step that sends a preedit string.</summary>
    private const int StepPreedit = 2;

    /// <summary>The step that sends a commit string.</summary>
    private const int StepCommit = 3;

    /// <summary>The step that sends a delete of surrounding text.</summary>
    private const int StepDelete = 4;

    /// <summary>The most events one fuzz run sends.</summary>
    private const int MostSteps = 8;

    /// <summary>The fuzz step that gives a control the text input.</summary>
    private const int StepStart = 5;

    /// <summary>The fuzz step that takes it away.</summary>
    private const int StepStop = 6;

    /// <summary>A content hint bit the protocol does not have.</summary>
    private const int UnknownHint = 1 << 20;

    /// <summary>A purpose the protocol does not have.</summary>
    private const int UnknownPurpose = 99;

    /// <summary>The commits seen after focusing, leaving the control and focusing another.</summary>
    private const int ThreeRequests = 3;

    /// <summary>The rectangle of the text cursor the tests give, in pixels.</summary>
    private static readonly TextInputArea Area = new(10, 20, 3, 16);

    /// <summary>Where the text cursor moves to.</summary>
    private static readonly TextInputArea Moved = new(30, 40, 2, 18);

    /// <summary>A control that takes ordinary text.</summary>
    private static readonly TextInputState Typing = new(Area, TextContentPurpose.Normal, TextContentHints.None);

    /// <summary>Verifies the window enables the text input when it takes the keyboard focus, with the rectangle, and disables it when it loses it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FocusEnablesAndDisablesTheTextInput()
    {
        using var harness = WaylandWindowHarness.Start();
        harness.Window.StartTextInput(Typing);

        harness.Compositor.SendTextInputEnter();
        await Assert.That(harness.Flush()).IsTrue();
        var enabled = harness.Compositor.Count(EnableRequest);
        var commitsAfterEnter = harness.Compositor.Count(CommitRequest);
        harness.Compositor.SendTextInputLeave();
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(enabled).IsEqualTo(1);
        await Assert.That(commitsAfterEnter).IsEqualTo(1);
        await Assert.That(harness.Compositor.Count(DisableRequest)).IsEqualTo(1);
        await Assert.That(harness.Compositor.Count(CommitRequest)).IsEqualTo(TwoRequests);
    }

    /// <summary>Verifies that a later version asks for the keyboard where the user can type, and commits the surface for the rectangle.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LaterVersion_AsksForTheKeyboardWhereTheUserCanType()
    {
        using var harness = WaylandWindowHarness.Start(new() { TextInputVersion = TwoRequests });
        harness.Window.StartTextInput(Typing);
        var surfaceBefore = harness.Compositor.Count(SurfaceCommitRequest);
        harness.Compositor.SendTextInputEnter();
        await Assert.That(harness.Flush()).IsTrue();
        harness.Window.SetTextInputArea(Moved);
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(harness.Compositor.Count(RectangleRequest)).IsEqualTo(TwoRequests);
        await Assert.That(harness.Compositor.Count(CommitRequest)).IsEqualTo(TwoRequests);
        await Assert.That(harness.Compositor.Count(ShowRequest)).IsEqualTo(TwoRequests);
        await Assert.That(harness.Compositor.Count(HideRequest)).IsEqualTo(0);
        await Assert.That(harness.Compositor.Count(SurfaceCommitRequest) - surfaceBefore).IsGreaterThanOrEqualTo(TwoRequests);
    }

    /// <summary>Verifies that a later version is told where the cursor is in text that can only be read, and is asked for no keyboard.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LaterVersion_TellsAReadOnlyCursorAndAsksForNoKeyboard()
    {
        using var harness = WaylandWindowHarness.Start(new() { TextInputVersion = TwoRequests });
        harness.Window.StartTextInput(Typing with { IsReadOnly = true });
        harness.Compositor.SendTextInputEnter();
        await Assert.That(harness.Flush()).IsTrue();
        var shown = harness.Compositor.Count(ShowRequest);

        harness.Window.StartTextInput(Typing);
        await Assert.That(harness.Flush()).IsTrue();
        harness.Window.StartTextInput(Typing with { IsReadOnly = true });
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(shown).IsEqualTo(0);
        await Assert.That(harness.Compositor.Count(EnableRequest)).IsEqualTo(1);
        await Assert.That(harness.Compositor.Count(RectangleRequest)).IsEqualTo(ThreeRequests);
        await Assert.That(harness.Compositor.Count(ShowRequest)).IsEqualTo(1);
        await Assert.That(harness.Compositor.Count(HideRequest)).IsEqualTo(1);
    }

    /// <summary>Verifies that the first version is not turned on for text that can only be read, because that would raise a keyboard.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FirstVersion_IsNotTurnedOnForReadOnlyText()
    {
        using var harness = WaylandWindowHarness.Start();
        harness.Window.StartTextInput(Typing with { IsReadOnly = true });
        harness.Compositor.SendTextInputEnter();
        await Assert.That(harness.Flush()).IsTrue();
        var whileReadOnly = harness.Compositor.Count(EnableRequest);

        harness.Window.StartTextInput(Typing);
        await Assert.That(harness.Flush()).IsTrue();
        harness.Window.StartTextInput(Typing with { IsReadOnly = true });
        harness.Window.StartTextInput(Typing with { IsReadOnly = true, Caret = Moved });
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(whileReadOnly).IsEqualTo(0);
        await Assert.That(harness.Compositor.Count(EnableRequest)).IsEqualTo(1);
        await Assert.That(harness.Compositor.Count(DisableRequest)).IsEqualTo(1);
        await Assert.That(harness.Compositor.Count(ShowRequest)).IsEqualTo(0);
    }

    /// <summary>Verifies the rectangle is sent in logical units, only while the text input is enabled, and a commit follows it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetTextInputArea_SendsTheRectangleWhileEnabled()
    {
        using var harness = WaylandWindowHarness.Start();
        harness.Window.SetTextInputArea(Area);
        harness.Window.StartTextInput(Typing);
        harness.Window.SetTextInputArea(Area);
        await Assert.That(harness.Flush()).IsTrue();
        var whileDisabled = harness.Compositor.Count(RectangleRequest);

        harness.Compositor.SendTextInputEnter();
        await Assert.That(harness.Flush()).IsTrue();
        harness.Window.SetTextInputArea(Area);
        harness.Window.SetTextInputArea(Moved);
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(whileDisabled).IsEqualTo(0);
        await Assert.That(harness.Compositor.Count(RectangleRequest)).IsEqualTo(TwoRequests);
        await Assert.That(harness.Compositor.Count(CommitRequest)).IsEqualTo(TwoRequests);
        await Assert.That(harness.Compositor.Last(RectangleRequest)!.Values).IsEquivalentTo([(uint)Moved.X, (uint)Moved.Y, (uint)Moved.Width, (uint)Moved.Height]);
    }

    /// <summary>Verifies the first commit after focus carries the whole state, an empty caret widened, and nothing is committed before it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Focus_SendsTheWholeStateInOneCommit()
    {
        using var harness = WaylandWindowHarness.Start();
        const TextContentHints Secret = TextContentHints.HiddenText | TextContentHints.SensitiveData;
        harness.Window.StartTextInput(new(new(Area.X, Area.Y, 0, 0), TextContentPurpose.Password, Secret));

        harness.Compositor.SendTextInputEnter();
        await Assert.That(harness.Flush()).IsTrue();

        string[] sent = [.. harness.Compositor.Requests.Where(static r => r.Name.StartsWith("zwp_text_input_v3.", StringComparison.Ordinal)).Select(static r => r.Name)];
        await Assert.That(string.Join(',', sent)).IsEqualTo(string.Join(',', EnableRequest, ContentRequest, RectangleRequest, CommitRequest));
        await Assert.That(harness.Compositor.Last(ContentRequest)!.Values).IsEquivalentTo([(uint)Secret, (uint)TextContentPurpose.Password]);
        await Assert.That(harness.Compositor.Last(RectangleRequest)!.Values).IsEquivalentTo([(uint)Area.X, (uint)Area.Y, 1U, 1U]);
    }

    /// <summary>Verifies a change to the focused control is committed once, and telling the same again sends nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChangingTheControl_CommitsOnce_AndRepeatingItSendsNothing()
    {
        using var harness = WaylandWindowHarness.Start();
        harness.Compositor.SendTextInputEnter();
        await Assert.That(harness.Flush()).IsTrue();
        var withoutControl = harness.Compositor.Count(CommitRequest);

        harness.Window.StartTextInput(Typing);
        harness.Window.StartTextInput(Typing);
        harness.Window.StartTextInput(Typing with { Purpose = (TextContentPurpose)UnknownPurpose, Hints = (TextContentHints)UnknownHint | TextContentHints.Latin });
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(withoutControl).IsEqualTo(0);
        await Assert.That(harness.Compositor.Count(EnableRequest)).IsEqualTo(1);
        await Assert.That(harness.Compositor.Count(CommitRequest)).IsEqualTo(TwoRequests);
        await Assert.That(harness.Compositor.Last(ContentRequest)!.Values).IsEquivalentTo([(uint)TextContentHints.Latin, (uint)TextContentPurpose.Normal]);
    }

    /// <summary>Verifies blur disables and commits, and the next control enables again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Blur_DisablesAndTheNextControlEnables()
    {
        using var harness = WaylandWindowHarness.Start();
        harness.Compositor.SendTextInputEnter();
        await Assert.That(harness.Flush()).IsTrue();

        harness.Window.StartTextInput(Typing);
        harness.Window.StopTextInput();
        harness.Window.StopTextInput();
        harness.Window.StartTextInput(Typing);
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(harness.Compositor.Count(EnableRequest)).IsEqualTo(TwoRequests);
        await Assert.That(harness.Compositor.Count(DisableRequest)).IsEqualTo(1);
        await Assert.That(harness.Compositor.Count(CommitRequest)).IsEqualTo(ThreeRequests);
    }

    /// <summary>Verifies a done for the control before, or with none focused, types nothing, and a later one behind the client still does.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Done_BeforeTheEnablingCommit_IsIgnored()
    {
        using var harness = WaylandWindowHarness.Start();
        harness.Window.StartTextInput(Typing);
        harness.Compositor.SendTextInputEnter();
        await Assert.That(harness.Flush()).IsTrue();
        harness.Window.StopTextInput();
        harness.Compositor.SendCommitString("blurred");
        harness.Compositor.SendTextInputDone(ThreeRequests);
        await Assert.That(harness.Flush()).IsTrue();
        harness.Window.StartTextInput(Typing);

        // The third commit enabled this control, so a done counting two belongs to the blur before it.
        harness.Compositor.SendCommitString("stale");
        harness.Compositor.SendTextInputDone(TwoRequests);
        harness.Window.SetTextInputArea(Moved);
        harness.Compositor.SendCommitString("a");
        harness.Compositor.SendTextInputDone(ThreeRequests);
        await Assert.That(harness.Flush()).IsTrue();

        char[] typed = [.. harness.Events.Where(static e => e.Kind == WindowEventKind.TextInput).Select(static e => (char)e.Code)];
        await Assert.That(new string(typed)).IsEqualTo("a");
        await Assert.That(harness.Compositor.Count(CommitRequest)).IsEqualTo(ThreeRequests + 1);
    }

    /// <summary>Verifies the text being built is published after done, with its cursor counted in UTF-16 units, and that a commit types the text and ends it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PreeditThenCommit_ShowsThenTypesTheText()
    {
        using var harness = WaylandWindowHarness.Start();
        List<TextComposition> compositions = [];
        using var watch = harness.Window.Compositions.SubscribeSafe(compositions.Add);
        harness.Window.StartTextInput(Typing);
        harness.Compositor.SendTextInputEnter();

        harness.Compositor.SendPreedit(AstralText, AfterAstralBytes, AfterAstralBytes);
        await Assert.That(harness.Flush()).IsTrue();
        await Assert.That(compositions.Count).IsEqualTo(0);
        harness.Compositor.SendTextInputDone(1);
        await Assert.That(harness.Flush()).IsTrue();
        var shown = compositions.Single();
        harness.Compositor.SendCommitString("ab");
        harness.Compositor.SendPreedit(null, 0, 0);
        harness.Compositor.SendTextInputDone(1);
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(shown).IsEqualTo(new(AstralText, AfterAstralUnits, AfterAstralUnits));
        await Assert.That(compositions.Count).IsEqualTo(TwoRequests);
        await Assert.That(compositions[1].Text).IsEqualTo(string.Empty);
        char[] typed = [.. harness.Events.Where(static e => e.Kind == WindowEventKind.TextInput).Select(static e => (char)e.Code)];
        await Assert.That(new string(typed)).IsEqualTo("ab");
    }

    /// <summary>Verifies a commit of text beyond the basic plane is typed as one character, and an empty commit types nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Commit_TypesEachScalarOnce()
    {
        using var harness = WaylandWindowHarness.Start();
        harness.Window.StartTextInput(Typing);
        harness.Compositor.SendTextInputEnter();

        harness.Compositor.SendCommitString("\U0001F600");
        harness.Compositor.SendTextInputDone(1);
        harness.Compositor.SendCommitString(string.Empty);
        harness.Compositor.SendTextInputDone(1);
        await Assert.That(harness.Flush()).IsTrue();

        WindowEvent[] typed = [.. harness.Events.Where(static e => e.Kind == WindowEventKind.TextInput)];
        await Assert.That(typed.Length).IsEqualTo(1);
        await Assert.That(typed[0].Code).IsEqualTo(0x1F600U);
    }

    /// <summary>Verifies a delete request is read and ignored, because the window sends no surrounding text, and leaving the focus drops text being built.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DeleteSurroundingText_IsIgnored_AndLeavingDropsThePreedit()
    {
        using var harness = WaylandWindowHarness.Start();
        List<TextComposition> compositions = [];
        using var watch = harness.Window.Compositions.SubscribeSafe(compositions.Add);
        harness.Window.StartTextInput(Typing);
        harness.Compositor.SendTextInputEnter();
        harness.Compositor.SendPreedit("ka", 0, TwoRequests);
        harness.Compositor.SendTextInputDone(1);
        harness.Compositor.SendDeleteSurrounding(1, 0);
        harness.Compositor.SendTextInputLeave();
        harness.Compositor.SendCommitString("late");
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(compositions.Select(static c => c.Text)).IsEquivalentTo(["ka", string.Empty]);
        await Assert.That(harness.Events.Count(static e => e.Kind == WindowEventKind.TextInput)).IsEqualTo(0);
    }

    /// <summary>Verifies a compositor with no text input manager leaves the window working and its input method calls harmless.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WithoutTheManager_NothingIsRequested()
    {
        using var harness = WaylandWindowHarness.Start(new() { HasTextInput = false });

        harness.Window.StartTextInput(Typing);
        harness.Window.SetTextInputArea(Area);
        harness.Window.StopTextInput();
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(harness.Compositor.Count(RectangleRequest)).IsEqualTo(0);
        await Assert.That(harness.Compositor.Count("zwp_text_input_manager_v3.get_text_input")).IsEqualTo(0);
    }

    /// <summary>Verifies places counted in UTF-8 bytes map to UTF-16 indexes inside the text, in step with the text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Utf16IndexOf_StaysInsideTheText_AndNeverGoesBackwards()
    {
        var checkedCases = 0;
        Gen.String[0, LongestText].Select(Gen.Int[0, MostBytes]).Sample(
            pair =>
            {
                checkedCases++;
                var text = pair.Item1;
                var first = TextCommits.Utf16IndexOf(text, pair.Item2);
                var second = TextCommits.Utf16IndexOf(text, pair.Item2 + 1);
                var inside = first >= 0 && first <= text.Length;
                var notOnATrailSurrogate = first == text.Length || !char.IsLowSurrogate(text[first]);
                return inside && notOnATrailSurrogate && second >= first;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
        await Assert.That(TextCommits.Utf16IndexOf("abc", -1)).IsEqualTo(-1);
    }

    /// <summary>Verifies committed text is typed back, scalar for scalar, whatever the text is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Report_TypesEveryScalarOfTheText()
    {
        var checkedCases = 0;
        Gen.String[0, LongestText].Sample(
            text =>
            {
                checkedCases++;
                List<WindowEvent> typed = [];
                using var watch = new Signal<WindowEvent>();
                using var subscription = watch.SubscribeSafe(typed.Add);
                TextCommits.Report(text, 0, watch);
                var scalars = text.EnumerateRunes().Select(static r => (uint)r.Value);
                return typed.Select(static e => e.Code).SequenceEqual(scalars);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies any run of text input events leaves the window working.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRunOfEvents_LeavesTheWindowWorking()
    {
        var checkedCases = 0;

        // One window takes every run, so the display variable it reads is set once, and the runs stay on one thread.
        using var harness = WaylandWindowHarness.Start();
        Gen.Int[0, MostSteps].Array[0, MostSteps].Sample(
            steps =>
            {
                checkedCases++;
                foreach (var step in steps)
                {
                    Step(harness, step);
                }

                return harness.Flush();
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>The text around the cursor is sent with its places counted in bytes, and a change the input method did not make says so.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SurroundingText_IsSentInBytes()
    {
        using var harness = WaylandWindowHarness.Start();
        harness.Window.StartTextInput(Surrounded(AstralText, AfterAstralUnits, 1));

        harness.Compositor.SendTextInputEnter();
        await Assert.That(harness.Flush()).IsTrue();

        var sent = harness.Compositor.Last(SurroundingRequest)!;
        await Assert.That(sent.Text).IsEqualTo(AstralText);
        await Assert.That(sent.Values).IsEquivalentTo([(uint)AfterAstralBytes, (uint)BytesToAnchor]);
        await Assert.That(harness.Compositor.Count(CauseRequest)).IsEqualTo(1);
    }

    /// <summary>A deletion is reported in characters before the text committed with it, and the change that follows is the input method\x27s.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Deletion_IsReportedBeforeTheCommit()
    {
        using var harness = WaylandWindowHarness.Start();
        harness.Window.StartTextInput(Surrounded(AstralText, AfterAstralUnits, AfterAstralUnits));
        harness.Compositor.SendTextInputEnter();
        await Assert.That(harness.Flush()).IsTrue();

        harness.Compositor.SendDeleteSurrounding(EmojiBytes, 1);
        harness.Compositor.SendCommitString("x");
        harness.Compositor.SendTextInputDone(1);
        await Assert.That(harness.Flush()).IsTrue();
        harness.Window.StartTextInput(Surrounded("ax", TwoRequests, TwoRequests));
        await Assert.That(harness.Flush()).IsTrue();

        WindowEvent[] edits = [.. harness.Events.Where(static e => e.Kind is WindowEventKind.SurroundingDeleted or WindowEventKind.TextInput)];
        await Assert.That(edits.Length).IsEqualTo(TwoRequests);
        await Assert.That(edits[0]).IsEqualTo(new(WindowEventKind.SurroundingDeleted, EmojiUnits, 1, 0, 0));
        await Assert.That(edits[1].Code).IsEqualTo('x');
        await Assert.That(harness.Compositor.Count(SurroundingRequest)).IsEqualTo(TwoRequests);
        await Assert.That(harness.Compositor.Count(CauseRequest)).IsEqualTo(1);
    }

    /// <summary>A deletion counted in text that is out of date, that reaches nothing, or for a control whose text is not told, is dropped.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Deletion_WithNothingToCountIn_IsDropped()
    {
        using var harness = WaylandWindowHarness.Start();
        harness.Window.StartTextInput(Surrounded(AstralText, 0, 0));
        harness.Compositor.SendTextInputEnter();
        await Assert.That(harness.Flush()).IsTrue();
        harness.Window.SetTextInputArea(Moved);

        // The done counts one commit of the two sent.
        harness.Compositor.SendDeleteSurrounding(0, 1);
        harness.Compositor.SendTextInputDone(1);

        // Nothing lies before the cursor, and a deletion of nothing asks nothing.
        harness.Compositor.SendDeleteSurrounding(EmojiBytes, 0);
        harness.Compositor.SendTextInputDone(TwoRequests);
        harness.Compositor.SendDeleteSurrounding(0, 0);
        harness.Compositor.SendTextInputDone(TwoRequests);
        await Assert.That(harness.Flush()).IsTrue();
        harness.Window.StartTextInput(Typing);
        harness.Compositor.SendDeleteSurrounding(1, 1);
        harness.Compositor.SendTextInputDone(ThreeRequests);
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(harness.Events.Count(static e => e.Kind == WindowEventKind.SurroundingDeleted)).IsEqualTo(0);
    }

    /// <summary>A long text is cut around the cursor to what the protocol takes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LongSurroundingText_IsCut()
    {
        using var harness = WaylandWindowHarness.Start();
        harness.Window.StartTextInput(Surrounded(new('a', LongText), LongText, LongText));

        harness.Compositor.SendTextInputEnter();
        await Assert.That(harness.Flush()).IsTrue();

        var sent = harness.Compositor.Last(SurroundingRequest)!;
        await Assert.That(sent.Text!.Length).IsEqualTo(ProtocolBytes);
        await Assert.That(sent.Values).IsEquivalentTo([(uint)ProtocolBytes, (uint)ProtocolBytes]);
    }

    /// <summary>Makes a control\x27s state with text around its cursor.</summary>
    /// <param name="text">The text.</param>
    /// <param name="cursor">The cursor.</param>
    /// <param name="anchor">The anchor.</param>
    /// <returns>The state.</returns>
    private static TextInputState Surrounded(string text, int cursor, int anchor) =>
        Typing with { SurroundingText = text, SurroundingCursor = cursor, SurroundingAnchor = anchor };

    /// <summary>Does one thing, chosen by number: a control taking or losing the text input, or an event from the compositor.</summary>
    /// <param name="harness">The window and compositor.</param>
    /// <param name="step">The kind.</param>
    private static void Step(WaylandWindowHarness harness, int step)
    {
        switch (step % MostSteps)
        {
            case StepStart:
                {
                    harness.Window.StartTextInput(Typing with { Purpose = (TextContentPurpose)step });
                    break;
                }

            case StepStop:
                {
                    harness.Window.StopTextInput();
                    break;
                }

            default:
                {
                    SendStep(harness.Compositor, step);
                    break;
                }
        }
    }

    /// <summary>Sends one kind of text input event, chosen by number.</summary>
    /// <param name="compositor">The compositor.</param>
    /// <param name="step">The kind.</param>
    private static void SendStep(FakeWaylandCompositor compositor, int step)
    {
        switch (step % MostSteps)
        {
            case StepEnter:
                {
                    compositor.SendTextInputEnter();
                    break;
                }

            case StepLeave:
                {
                    compositor.SendTextInputLeave();
                    break;
                }

            case StepPreedit:
                {
                    compositor.SendPreedit("ka\U0001F600", step, -step);
                    break;
                }

            case StepCommit:
                {
                    compositor.SendCommitString("x");
                    break;
                }

            case StepDelete:
                {
                    compositor.SendDeleteSurrounding((uint)step, (uint)step);
                    break;
                }

            default:
                {
                    compositor.SendTextInputDone((uint)step);
                    break;
                }
        }
    }
}
