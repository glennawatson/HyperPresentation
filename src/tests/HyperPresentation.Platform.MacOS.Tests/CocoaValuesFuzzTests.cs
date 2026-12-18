// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Rendering.Metal.ObjectiveC;
using HyperPresentation.Testing;
using HyperPresentation.Testing.Cocoa;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Platform.MacOS.Tests;

/// <summary>Fuzz tests of the macOS values and helpers that need no AppKit object.</summary>
public sealed class CocoaValuesFuzzTests
{
    /// <summary>How far apart two converted measures may be.</summary>
    private const double Tolerance = 0.000_001;

    /// <summary>The response code of an alert's first button.</summary>
    private const int FirstButton = 1000;

    /// <summary>The modifier bits of a key event that stand for Shift, Control, Option and Command.</summary>
    private const ulong ModifierBits = (1UL << 17) | (1UL << 18) | (1UL << 19) | (1UL << 20);

    /// <summary>The button number of the middle mouse button.</summary>
    private const int MiddleButton = 2;

    /// <summary>The most handles a scope is given.</summary>
    private const int Capacity = 4;

    /// <summary>A generator of coordinates far wider than any screen.</summary>
    private static readonly Gen<int> Coordinate = Gen.Int[-1_000_000, 1_000_000];

    /// <summary>Pieces that shortcut text is built from.</summary>
    private static readonly string[] Gestures = ["Ctrl", "Cmd", "Shift", "Alt", "Option", "+", "A", "z", "F5", "Plus", "Esc", "PageUp", string.Empty, " ", "Hyper"];

    /// <summary>Verifies every response to an alert is one of its buttons' answers or the dismissed one.</summary>
    [Test]
    public void Alert_AnyResponse_IsAnAnswer() =>
        Gen.Select(Gen.Int, FuzzValues.Int, Gen.Int, static (response, buttons, kind) => new Alert(response, (MessageButtons)buttons, (MessageKind)kind))
            .Sample(
                static alert =>
                {
                    var answers = CocoaAlert.AnswersOf(alert.Buttons);
                    var answer = CocoaAlert.AnswerOf(alert.Response, answers, MessageResult.Cancel);
                    var at = alert.Response - (long)FirstButton;
                    var expected = at >= 0 && at < answers.Length ? answers[at] : MessageResult.Cancel;
                    return answer == expected && CocoaAlert.TitleOf(answer).Length > 0 && Enum.IsDefined(CocoaAlert.StyleOf(alert.Kind));
                },
                iter: FuzzCounts.Iterations);

    /// <summary>Verifies the constants copied from AppKit keep AppKit's values.</summary>
    [Test]
    public void Constants_MatchAppKit() =>
        Gen.OneOf(
                new Constant((long)CocoaAlertStyle.Warning, (long)NSAlertStyle.Warning),
                new((long)CocoaAlertStyle.Informational, (long)NSAlertStyle.Informational),
                new((long)CocoaAlertStyle.Critical, (long)NSAlertStyle.Critical),
                new((long)CocoaWindowStyle.Titled, (long)NSWindowStyle.Titled),
                new((long)CocoaWindowStyle.Closable, (long)NSWindowStyle.Closable),
                new((long)CocoaWindowStyle.Miniaturizable, (long)NSWindowStyle.Miniaturizable),
                new((long)CocoaWindowStyle.Resizable, (long)NSWindowStyle.Resizable),
                new((long)CocoaTrackingAreaOptions.MouseEnteredAndExited, (long)NSTrackingAreaOptions.MouseEnteredAndExited),
                new((long)CocoaTrackingAreaOptions.ActiveAlways, (long)NSTrackingAreaOptions.ActiveAlways),
                new((long)CocoaTrackingAreaOptions.InVisibleRect, (long)NSTrackingAreaOptions.InVisibleRect),
                new((long)CocoaEventType.LeftMouseDown, (long)NSEventType.LeftMouseDown),
                new((long)CocoaEventType.LeftMouseUp, (long)NSEventType.LeftMouseUp),
                new((long)CocoaEventType.RightMouseDown, (long)NSEventType.RightMouseDown),
                new((long)CocoaEventType.RightMouseUp, (long)NSEventType.RightMouseUp),
                new((long)CocoaEventType.MouseMoved, (long)NSEventType.MouseMoved),
                new((long)CocoaEventType.LeftMouseDragged, (long)NSEventType.LeftMouseDragged),
                new((long)CocoaEventType.RightMouseDragged, (long)NSEventType.RightMouseDragged),
                new((long)CocoaEventType.MouseEntered, (long)NSEventType.MouseEntered),
                new((long)CocoaEventType.MouseExited, (long)NSEventType.MouseExited),
                new((long)CocoaEventType.KeyDown, (long)NSEventType.KeyDown),
                new((long)CocoaEventType.KeyUp, (long)NSEventType.KeyUp),
                new((long)CocoaEventType.ApplicationDefined, (long)NSEventType.ApplicationDefined),
                new((long)CocoaEventType.ScrollWheel, (long)NSEventType.ScrollWheel),
                new((long)CocoaEventType.OtherMouseDown, (long)NSEventType.OtherMouseDown),
                new((long)CocoaEventType.OtherMouseUp, (long)NSEventType.OtherMouseUp),
                new((long)CocoaEventType.OtherMouseDragged, (long)NSEventType.OtherMouseDragged))
            .Sample(static constant => constant.Ours == constant.AppKits, iter: FuzzCounts.Iterations);

    /// <summary>Verifies any key code and modifier bits read as a key and the four modifiers alone.</summary>
    [Test]
    public void Input_AnyKeyAndFlags_AreRead() =>
        Gen.Select(Gen.UShort, Gen.ULong, static (code, flags) => new KeyPress(code, flags))
            .Sample(
                static press => Enum.IsDefined(CocoaInput.ToKey(press.Code))
                    && CocoaInput.ToModifiers(press.Flags) == CocoaInput.ToModifiers(press.Flags & ModifierBits)
                    && CocoaInput.ToModifiers(press.Flags & ~ModifierBits) == KeyModifiers.None,
                iter: FuzzCounts.Iterations);

    /// <summary>Verifies any shortcut text gives no shortcut or a key with only the modifiers macOS menus take.</summary>
    [Test]
    public void Shortcut_AnyText_IsAKeyOrNothing() =>
        Gen.Frequency(
                (FuzzCounts.Common, Gen.OneOf(Gestures).Array[0, 5].Select(static parts => (string?)string.Concat(parts))),
                (FuzzCounts.Rare, FuzzValues.Text))
            .Sample(
                static gesture =>
                {
                    var shortcut = CocoaShortcut.From(gesture);
                    return shortcut.Key.Length == 0 ? shortcut == CocoaShortcut.None : (shortcut.Modifiers & ~ModifierBits) == 0;
                },
                iter: FuzzCounts.Iterations);

    /// <summary>Verifies only printable characters of any typed text are reported, one event each.</summary>
    [Test]
    public void Text_AnyCharacters_ReportsThePrintable() =>
        Gen.String.Sample(
            static text =>
            {
                using var events = new Signal<WindowEvent>();
                List<WindowEvent> seen = [];
                using var subscription = events.Subscribe(seen.Add);
                CocoaText.Report(text, 0, events);
                var expected = 0;
                foreach (var rune in text.EnumerateRunes())
                {
                    expected += CocoaText.IsText(rune.Value) ? 1 : 0;
                }

                return seen.Count == expected;
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Verifies any run of marked text keeps its selection inside the text and ends it once.</summary>
    [Test]
    public void Composer_AnyMarks_StayInsideTheText() =>
        Gen.Select(Gen.Int[0, 2], FuzzValues.Text, Gen.ULong, Gen.ULong, static (act, text, location, length) => new Edit(act, text ?? string.Empty, new(location, length)))
            .Array[1, 12]
            .Sample(RunEdits, iter: FuzzCounts.Iterations);

    /// <summary>Verifies every role names an accessibility role, a multi-line field is a text area and only two roles have a subrole.</summary>
    [Test]
    public void Roles_AnyRoleAndStates_AreNamed() =>
        Gen.Select(FuzzValues.Int, Gen.Int, static (role, states) => new Kind((AccessibleRole)role, (AccessibleStates)states))
            .Sample(
                static kind =>
                {
                    var role = MacRoles.RoleOf(kind.Role, kind.States);
                    var area = kind.Role == AccessibleRole.Edit && (kind.States & AccessibleStates.MultiLine) != 0;
                    var subrole = MacRoles.SubroleOf(kind.Role) is not null;
                    return role.StartsWith("AX", StringComparison.Ordinal)
                        && (role == "AXTextArea") == area
                        && subrole == (kind.Role is AccessibleRole.ToggleButton or AccessibleRole.Dialog)
                        && MacRoles.StaticText == "AXStaticText";
                },
                iter: FuzzCounts.Iterations);

    /// <summary>Verifies a scope releases each handle it is given exactly once, newest first, and releases one it cannot hold.</summary>
    [Test]
    public void OwnedHandles_ReleaseEachHandleOnce() =>
        Gen.Int[-3, 3].Array[0, Capacity + Capacity].Sample(RunScope, iter: FuzzCounts.Iterations);

    /// <summary>Verifies an area given in pixels converts to points measured from the bottom of the screen.</summary>
    [Test]
    public void ScreenFrame_AnyArea_IsFlipped() =>
        Gen.Select(Gen.Int[1, 4], Gen.Int[0, 10_000], Coordinate, Coordinate, Coordinate, static (scale, height, x, y, side) => new Area(new(scale, height), new(x, y, side, side)))
            .Sample(
                static area =>
                {
                    var converted = area.Frame.ToCocoa(area.Bounds);
                    var bottom = ((long)area.Bounds.Y + area.Bounds.Height) / area.Frame.Scale;
                    return Math.Abs(converted.Width - (area.Bounds.Width / area.Frame.Scale)) < Tolerance
                        && Math.Abs(converted.Y - (area.Frame.ScreenHeight - bottom)) < Tolerance
                        && ScreenFrame.Of(ObjectiveCObject.None) == new ScreenFrame(1, 0)
                        && Math.Abs(ScreenFrame.HeightOf(ObjectiveCObject.None, area.Frame.ScreenHeight) - area.Frame.ScreenHeight) < Tolerance;
                },
                iter: FuzzCounts.Iterations);

    /// <summary>Verifies the window's decisions about frames, tracking areas, buttons and cursors for any input.</summary>
    [Test]
    public void Window_AnyEvent_IsDecidedByItsRules() =>
        Gen.Select(Gen.Int[0, 30], Gen.Int[0, 4], Gen.Int[-2, 2], Gen.Int[-2, 2], static (type, button, area, other) => new Pointer((CocoaEventType)type, button, area, other))
            .Sample(
                static pointer =>
                {
                    var asked = 0;
                    var change = CocoaWindow.PointerChangeOf(pointer.Type, pointer.Button, button =>
                    {
                        asked++;
                        return button;
                    });
                    var other = pointer.Type is CocoaEventType.OtherMouseDown or CocoaEventType.OtherMouseUp;
                    var exited = CocoaWindow.Exited(pointer.Area, pointer.Own);
                    return asked == (other ? 1 : 0)
                        && (!other || (change.Button == PointerButtons.Middle) == (pointer.Button == MiddleButton))
                        && (exited.Kind == WindowEventKind.PointerLeft) == (pointer.Area == pointer.Own)
                        && !CocoaWindow.CanPresent(pointer.Button, new(pointer.Area, pointer.Own), ObjectiveCObject.None)
                        && new CocoaPointerChange(change.Kind, change.Button) == change;
                },
                iter: FuzzCounts.Iterations);

    /// <summary>Verifies a range keeps what it is made of and the empty range is the one that is not found.</summary>
    [Test]
    public void Range_KeepsItsParts() =>
        Gen.Select(Gen.ULong, Gen.ULong, static (location, length) => new CocoaRange(location, length))
            .Sample(
                static range => new CocoaRange(range.Location, range.Length) == range
                    && CocoaRange.None.Location == CocoaRange.NotFound
                    && CocoaRange.None.Length == 0,
                iter: FuzzCounts.Iterations);

    /// <summary>Gives a composer a run of edits and checks what it reports.</summary>
    /// <param name="edits">The edits.</param>
    /// <returns><see langword="true"/> when the reports are well formed.</returns>
    private static bool RunEdits(Edit[] edits)
    {
        using var events = new Signal<WindowEvent>();
        using var composer = new CocoaTextComposer(events);
        List<TextComposition> seen = [];
        using var subscription = composer.Compositions.Subscribe(seen.Add);
        var marked = 0;
        foreach (var edit in edits)
        {
            switch (edit.Act)
            {
                case 0:
                {
                    composer.Mark(edit.Text, edit.Selected);
                    marked = edit.Text.Length;
                    break;
                }

                case 1:
                {
                    composer.Insert(edit.Text);
                    marked = 0;
                    break;
                }

                default:
                {
                    composer.Unmark();
                    marked = 0;
                    break;
                }
            }

            if (composer.MarkedLength != marked || composer.HasMarkedText != (marked > 0) || (marked == 0) != (composer.MarkedRange == CocoaRange.None))
            {
                return false;
            }
        }

        composer.Fail(new InvalidOperationException("Kept."));
        var thrown = 0;
        for (var i = 0; i < MiddleButton; i++)
        {
            try
            {
                composer.ThrowKeptFailure();
            }
            catch (InvalidOperationException)
            {
                thrown++;
            }
        }

        return thrown == 1 && seen.TrueForAll(static found => found.CursorStart >= -1 && found.CursorStart <= found.CursorEnd && found.CursorEnd <= found.Text.Length);
    }

    /// <summary>Fills a scope with handles and checks what it releases.</summary>
    /// <param name="handles">The handles, where zero is no handle.</param>
    /// <returns><see langword="true"/> when every handle was released once.</returns>
    private static bool RunScope(int[] handles)
    {
        var releaser = new Releases();
        var held = new List<nint>();
        var refused = new List<nint>();
        Span<nint> storage = stackalloc nint[Capacity];
        var scope = new OwnedHandles<Releases>(releaser, storage);
        foreach (var handle in handles)
        {
            var full = scope.Count == Capacity && handle != 0;
            try
            {
                _ = scope.Add(handle);
                if (handle != 0)
                {
                    held.Add(handle);
                }
            }
            catch (InvalidOperationException) when (full)
            {
                refused.Add(handle);
            }
        }

        var counted = scope.Count;
        scope.Dispose();
        held.Reverse();
        refused.AddRange(held);
        return counted == held.Count && releaser.Released.SequenceEqual(refused);
    }

    /// <summary>A releaser that records what it releases.</summary>
    private sealed class Releases : IHandleReleaser
    {
        /// <summary>Gets the handles released, in order.</summary>
        public List<nint> Released { get; } = [];

        /// <inheritdoc/>
        public void Release(nint handle) => Released.Add(handle);
    }

    /// <summary>A response to an alert.</summary>
    /// <param name="Response">The response code.</param>
    /// <param name="Buttons">The buttons asked for.</param>
    /// <param name="Kind">The kind of message.</param>
    private sealed record Alert(int Response, MessageButtons Buttons, MessageKind Kind);

    /// <summary>One copied constant.</summary>
    /// <param name="Ours">The library's value.</param>
    /// <param name="AppKits">AppKit's value.</param>
    private sealed record Constant(long Ours, long AppKits);

    /// <summary>A key event's numbers.</summary>
    /// <param name="Code">The key code.</param>
    /// <param name="Flags">The modifier flags.</param>
    private sealed record KeyPress(ushort Code, ulong Flags);

    /// <summary>One edit of marked text.</summary>
    /// <param name="Act">Which edit.</param>
    /// <param name="Text">The text.</param>
    /// <param name="Selected">The selection within it.</param>
    private sealed record Edit(int Act, string Text, CocoaRange Selected);

    /// <summary>An element's role and states.</summary>
    /// <param name="Role">The role.</param>
    /// <param name="States">The states.</param>
    private sealed record Kind(AccessibleRole Role, AccessibleStates States);

    /// <summary>A screen and an area on it.</summary>
    /// <param name="Frame">The screen.</param>
    /// <param name="Bounds">The area in pixels.</param>
    private sealed record Area(ScreenFrame Frame, AccessibleBounds Bounds);

    /// <summary>A pointer event.</summary>
    /// <param name="Type">The event type.</param>
    /// <param name="Button">The button number.</param>
    /// <param name="Area">The tracking area left.</param>
    /// <param name="Own">The window's own tracking area.</param>
    private sealed record Pointer(CocoaEventType Type, int Button, int Area, int Own);
}
