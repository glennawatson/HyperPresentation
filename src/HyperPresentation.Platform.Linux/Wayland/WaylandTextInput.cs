// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>
/// The window's side of the Wayland text input protocol, which connects it to the desktop's input method. The input method sends the
/// text it is still building, and the text the user finished, and the window shows the first and types the second.
/// </summary>
/// <param name="connection">The compositor connection.</param>
/// <param name="typed">Receives each character the user committed.</param>
/// <param name="deleted">Told of text the input method takes away beside the cursor.</param>
/// <remarks>
/// Source: the <c>zwp_text_input_unstable_v3</c> protocol, interface <c>zwp_text_input_v3</c> version 1, as published in wayland-protocols. The
/// compositor sends enter, leave, preedit_string, commit_string, delete_surrounding_text and done. The window sends enable, disable,
/// set_content_type, set_cursor_rectangle and commit.
/// The text input is on only while the window has its focus and a control takes text. The changes the events carry apply together when done arrives, in this order: the old preedit goes, the commit
/// string is inserted, then the new preedit is shown. This window sends no surrounding text, so delete_surrounding_text has nothing to delete.
/// </remarks>
[DebuggerDisplay("WaylandTextInput: enabled {_enabled}")]
public sealed class WaylandTextInput(WaylandConnection connection, IObserver<TypedCharacter> typed, IObserver<SurroundingDeletion> deleted) : IDisposable
{
    /// <summary>The highest version of the interface this window speaks.</summary>
    public static readonly uint Version = 2;

    /// <summary>The zwp_text_input_manager_v3.get_text_input request.</summary>
    public static readonly int ManagerGetTextInput = 1;

    /// <summary>The zwp_text_input_v3.enable request.</summary>
    public static readonly int Enable = 1;

    /// <summary>The zwp_text_input_v3.disable request.</summary>
    public static readonly int Disable = 2;

    /// <summary>The zwp_text_input_v3.set_content_type request.</summary>
    public static readonly int SetContentType = 5;

    /// <summary>The set_surrounding_text request.</summary>
    public static readonly int SetSurroundingText = 3;

    /// <summary>The set_text_change_cause request.</summary>
    public static readonly int SetTextChangeCause = 4;

    /// <summary>The zwp_text_input_v3.set_cursor_rectangle request.</summary>
    public static readonly int SetCursorRectangle = 6;

    /// <summary>The zwp_text_input_v3.commit request.</summary>
    public static readonly int Commit = 7;

    /// <summary>The zwp_text_input_v3.show_input_panel request, from version 2.</summary>
    public static readonly int ShowInputPanel = 9;

    /// <summary>The zwp_text_input_v3.hide_input_panel request, from version 2.</summary>
    public static readonly int HideInputPanel = 10;

    /// <summary>The zwp_text_input_v3.enter event: the text input took the keyboard focus of a surface.</summary>
    public static readonly int EnterEvent;

    /// <summary>The zwp_text_input_v3.leave event.</summary>
    public static readonly int LeaveEvent = 1;

    /// <summary>The zwp_text_input_v3.preedit_string event.</summary>
    public static readonly int PreeditStringEvent = 2;

    /// <summary>The zwp_text_input_v3.commit_string event.</summary>
    public static readonly int CommitStringEvent = 3;

    /// <summary>The zwp_text_input_v3.delete_surrounding_text event.</summary>
    public static readonly int DeleteSurroundingTextEvent = 4;

    /// <summary>The zwp_text_input_v3.done event.</summary>
    public static readonly int DoneEvent = 5;

    /// <summary>The wl_registry interface name of the text input manager.</summary>
    /// <remarks>Internal: it is used as a case label, which needs a constant.</remarks>
    internal const string ManagerInterface = "zwp_text_input_manager_v3";

    /// <summary>Every content hint the protocol knows; another bit is a protocol error that ends the connection.</summary>
    private const uint KnownHints = 0x3FF;

    /// <summary>The most bytes of surrounding text the protocol takes.</summary>
    private const int SurroundingBytes = 4000;

    /// <summary>The text change cause for a change the input method did not make.</summary>
    private const uint OtherCause = 1;

    /// <summary>The first version that leaves the on-screen keyboard to the client to ask for, and applies the rectangle with the surface.</summary>
    private const uint PanelVersion = 2;

    /// <summary>Carries the text the input method is building.</summary>
    private readonly Signal<TextComposition> _compositions = new();

    /// <summary>The zwp_text_input_v3 object, or 0 before there is a seat and a manager.</summary>
    private uint _textInput;

    /// <summary>The version of the text input that was bound.</summary>
    private uint _version;

    /// <summary>The surface the text input entered.</summary>
    private uint _surface;

    /// <summary>Whether the on-screen keyboard was last asked to show.</summary>
    private bool _panelAsked;

    /// <summary>Whether the compositor gave this window the text input focus.</summary>
    private bool _entered;

    /// <summary>Whether the text input is switched on: the window has the focus and a control takes text.</summary>
    private bool _enabled;

    /// <summary>The control that takes text, or <see langword="null"/>.</summary>
    private TextInputState? _wanted;

    /// <summary>The number of the commit that switched the text input on.</summary>
    private uint _enableSerial;

    /// <summary>The number of commit requests sent, which the compositor's done event counts back.</summary>
    private uint _commits;

    /// <summary>The preedit text the compositor sent since the last done, or <see langword="null"/> when it sent none.</summary>
    private string? _pendingPreedit;

    /// <summary>The cursor start, in UTF-8 bytes, of the pending preedit.</summary>
    private int _pendingBegin = -1;

    /// <summary>The cursor end, in UTF-8 bytes, of the pending preedit.</summary>
    private int _pendingEnd = -1;

    /// <summary>The text to commit since the last done, or <see langword="null"/> when there is none.</summary>
    private string? _pendingCommit;

    /// <summary>Whether the window currently shows a preedit, which a commit or a new preedit replaces.</summary>
    private bool _showingPreedit;

    /// <summary>The surrounding text last sent, which the input method's byte counts are in.</summary>
    private SurroundingWindow? _sent;

    /// <summary>Whether the change being told next was made by the input method.</summary>
    private bool _fromInputMethod;

    /// <summary>The bytes to delete before the cursor at the next done.</summary>
    private uint _pendingBefore;

    /// <summary>The bytes to delete after the cursor at the next done.</summary>
    private uint _pendingAfter;

    /// <summary>Gets the text the input method is building. A composition with empty text means it ended.</summary>
    public IObservable<TextComposition> Compositions => _compositions;

    /// <summary>Gets the number of commit requests sent so far.</summary>
    public uint CommitCount => _commits;

    /// <summary>Gets a value indicating whether the text input is switched on.</summary>
    public bool IsEnabled => _enabled;

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => _compositions.Dispose();

    /// <summary>Makes the text input for a seat.</summary>
    /// <param name="manager">The bound zwp_text_input_manager_v3.</param>
    /// <param name="seat">The bound wl_seat.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Attach(uint manager, uint seat) => Attach(manager, seat, 1);

    /// <summary>Makes the text input of a seat from a manager bound at a version.</summary>
    /// <param name="manager">The bound manager.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="version">The version the manager was bound at.</param>
    public void Attach(uint manager, uint seat, uint version)
    {
        _version = version;
        _textInput = connection.NewId();
        var writer = connection.Writer;
        writer.Begin(manager, ManagerGetTextInput);
        writer.WriteUInt(_textInput);
        writer.WriteUInt(seat);
        writer.End();
        connection.Flush();
    }

    /// <summary>Says that a control takes text, or what changed about it.</summary>
    /// <param name="state">The control, its caret in the surface's logical units.</param>
    public void Start(in TextInputState state)
    {
        var told = _wanted;
        _wanted = state;
        if (!_entered)
        {
            return;
        }

        if (!CanTell(state))
        {
            if (_enabled)
            {
                Deactivate();
            }

            return;
        }

        if (!_enabled)
        {
            Activate();
            return;
        }

        if (told.GetValueOrDefault() == state)
        {
            return;
        }

        SendState(state);
        SendCommit();
        Apply(state);
        connection.Flush();
    }

    /// <summary>Says that no control takes text.</summary>
    public void Stop()
    {
        _wanted = null;
        if (_enabled)
        {
            Deactivate();
        }
    }

    /// <summary>Tells the input method where the text cursor of the control that takes text has moved to.</summary>
    /// <param name="x">Logical units from the left of the surface.</param>
    /// <param name="y">Logical units from the top of the surface.</param>
    /// <param name="width">The width in logical units.</param>
    /// <param name="height">The height in logical units.</param>
    public void SetArea(int x, int y, int width, int height)
    {
        if (_wanted is { } wanted)
        {
            Start(wanted with { Caret = new(x, y, width, height) });
        }
    }

    /// <summary>Handles an event of the text input.</summary>
    /// <param name="objectId">The object the event is for.</param>
    /// <param name="opcode">The event.</param>
    /// <param name="reader">The event's arguments.</param>
    /// <returns><see langword="true"/> when the event was the text input's.</returns>
    public bool TryHandle(uint objectId, int opcode, ref WaylandMessageReader reader)
    {
        if (_textInput == 0 || objectId != _textInput)
        {
            return false;
        }

        if (opcode == EnterEvent)
        {
            Enter(reader.ReadUInt());
        }
        else if (opcode == LeaveEvent)
        {
            Leave();
        }
        else if (opcode == PreeditStringEvent)
        {
            _pendingPreedit = reader.ReadString() ?? string.Empty;
            _pendingBegin = reader.ReadInt();
            _pendingEnd = reader.ReadInt();
        }
        else if (opcode == CommitStringEvent)
        {
            _pendingCommit = reader.ReadString();
        }
        else if (opcode == DeleteSurroundingTextEvent)
        {
            _pendingBefore = reader.ReadUInt();
            _pendingAfter = reader.ReadUInt();
        }
        else if (opcode == DoneEvent)
        {
            Done(reader.ReadUInt());
        }

        return true;
    }

    /// <summary>Takes the text input focus, and switches the text input on when a control takes text.</summary>
    /// <summary>Gets a value indicating whether the compositor can be told of a control. One that can only be read is told of only where that asks for no keyboard.</summary>
    /// <param name="state">What the control asks for.</param>
    /// <returns>Whether to enable the text input for it.</returns>
    private bool CanTell(in TextInputState state) => !state.IsReadOnly || _version >= PanelVersion;

    /// <summary>Takes the keyboard's arrival on a surface, turning the text input on for the control that waits.</summary>
    /// <param name="surface">The surface.</param>
    private void Enter(uint surface)
    {
        _entered = true;
        _surface = surface;
        if (_wanted is { } wanted && CanTell(wanted))
        {
            Activate();
        }
    }

    /// <summary>Gives up the text input focus, and switches the text input off.</summary>
    private void Leave()
    {
        _entered = false;
        if (_enabled)
        {
            Deactivate();
        }
    }

    /// <summary>Switches the text input on with the control's whole state in one commit.</summary>
    private void Activate()
    {
        _enabled = true;
        connection.Writer.Begin(_textInput, Enable);
        connection.Writer.End();
        var state = _wanted.GetValueOrDefault();
        SendState(state);
        SendCommit();
        _enableSerial = _commits;
        Apply(state);
        connection.Flush();
    }

    /// <summary>Drops the text being built and switches the text input off.</summary>
    private void Deactivate()
    {
        _enabled = false;
        _panelAsked = false;
        ClearPending();
        EndPreedit();
        var writer = connection.Writer;
        writer.Begin(_textInput, Disable);
        writer.End();
        SendCommit();
        connection.Flush();
    }

    /// <summary>Applies the changes the compositor sent since the last done: types the commit string, then shows the new preedit.</summary>
    /// <param name="serial">The number of commits the compositor had seen.</param>
    private void Done(uint serial)
    {
        // A done sent before the compositor saw the enabling commit belongs to the control that had the text input before. A later one that
        // is behind still carries the user's text, so it is applied, and nothing is sent back.
        if (!_enabled || (int)(serial - _enableSerial) < 0)
        {
            ClearPending();
            return;
        }

        var commit = _pendingCommit;
        var preedit = _pendingPreedit;
        var begin = _pendingBegin;
        var end = _pendingEnd;
        var deleteBefore = _pendingBefore;
        var deleteAfter = _pendingAfter;
        ClearPending();

        // The old preedit goes first, as the protocol orders it, because a commit replaces it.
        EndPreedit();

        // A deletion counted in text that has since changed would remove the wrong characters.
        if (serial == _commits)
        {
            Delete(deleteBefore, deleteAfter);
        }

        _fromInputMethod |= !string.IsNullOrEmpty(commit);
        TextCommits.Report(commit, KeyModifiers.None, typed);
        if (string.IsNullOrEmpty(preedit))
        {
            return;
        }

        _showingPreedit = true;
        _compositions.OnNext(new(preedit, TextCommits.Utf16IndexOf(preedit, begin), TextCommits.Utf16IndexOf(preedit, end)));
    }

    /// <summary>Tells the window the old preedit is gone, when one was showing.</summary>
    private void EndPreedit()
    {
        if (!_showingPreedit)
        {
            return;
        }

        _showingPreedit = false;
        _compositions.OnNext(new(string.Empty, -1, -1));
    }

    /// <summary>Forgets the changes that were not applied yet.</summary>
    private void ClearPending()
    {
        _pendingPreedit = null;
        _pendingCommit = null;
        _pendingBegin = -1;
        _pendingEnd = -1;
        _pendingBefore = 0;
        _pendingAfter = 0;
    }

    /// <summary>Writes the content type and cursor rectangle requests.</summary>
    /// <param name="state">The control.</param>
    private void SendState(in TextInputState state)
    {
        var writer = connection.Writer;
        writer.Begin(_textInput, SetContentType);
        writer.WriteUInt((uint)state.Hints & KnownHints);
        writer.WriteUInt((uint)(Enum.IsDefined(state.Purpose) ? state.Purpose : TextContentPurpose.Normal));
        writer.End();
        SendRectangle(state.Caret);
        SendSurrounding(state);
    }

    /// <summary>Says where the text cursor is.</summary>
    /// <param name="caret">The cursor's rectangle, in the surface's logical units.</param>
    private void SendRectangle(in TextInputArea caret)
    {
        var writer = connection.Writer;
        writer.Begin(_textInput, SetCursorRectangle);
        writer.WriteInt(caret.X);
        writer.WriteInt(caret.Y);

        // An empty rectangle gives the input method nothing to sit beside.
        writer.WriteInt(Math.Max(1, caret.Width));
        writer.WriteInt(Math.Max(1, caret.Height));
        writer.End();
    }

    /// <summary>
    /// Finishes a commit for a version that waits for the client: asks for the on-screen keyboard only where the user can type, and commits
    /// the surface, which is when the compositor takes the rectangle.
    /// </summary>
    /// <param name="state">What was just committed.</param>
    private void Apply(in TextInputState state)
    {
        if (_version < PanelVersion)
        {
            return;
        }

        var writer = connection.Writer;
        if (!state.IsReadOnly || _panelAsked)
        {
            writer.Begin(_textInput, state.IsReadOnly ? HideInputPanel : ShowInputPanel);
            writer.End();
            _panelAsked = !state.IsReadOnly;
        }

        writer.Begin(_surface, WaylandProtocol.SurfaceCommit);
        writer.End();
    }

    /// <summary>Writes the text around the cursor, cut to what the protocol takes, and why it changed.</summary>
    /// <param name="state">The control.</param>
    private void SendSurrounding(in TextInputState state)
    {
        var fromInputMethod = _fromInputMethod;
        _fromInputMethod = false;
        _sent = null;
        if (state.SurroundingText is not { } text)
        {
            return;
        }

        var window = SurroundingTexts.Around(text, state.SurroundingCursor, state.SurroundingAnchor, SurroundingBytes);
        _sent = window;
        var writer = connection.Writer;
        writer.Begin(_textInput, SetSurroundingText);
        writer.WriteString(window.Text);
        writer.WriteInt(Encoding.UTF8.GetByteCount(window.Text.AsSpan(0, window.Cursor)));
        writer.WriteInt(Encoding.UTF8.GetByteCount(window.Text.AsSpan(0, window.Anchor)));
        writer.End();

        // The protocol takes the input method as the cause unless told otherwise.
        if (fromInputMethod)
        {
            return;
        }

        writer.Begin(_textInput, SetTextChangeCause);
        writer.WriteUInt(OtherCause);
        writer.End();
    }

    /// <summary>Reports a deletion the input method asked for, in characters of the text it was given.</summary>
    /// <param name="before">The bytes before the cursor.</param>
    /// <param name="after">The bytes after it.</param>
    private void Delete(uint before, uint after)
    {
        if (_sent is not { } sent || (before == 0 && after == 0))
        {
            return;
        }

        var back = SurroundingTexts.UnitsBefore(sent.Text, sent.Cursor, (int)Math.Min(before, int.MaxValue));
        var forward = SurroundingTexts.UnitsAfter(sent.Text, sent.Cursor, (int)Math.Min(after, int.MaxValue));
        if (back == 0 && forward == 0)
        {
            return;
        }

        _fromInputMethod = true;
        deleted.OnNext(new(back, forward));
    }

    /// <summary>Sends the commit request that applies the requests before it, and counts it.</summary>
    private void SendCommit()
    {
        connection.Writer.Begin(_textInput, Commit);
        connection.Writer.End();
        _commits++;
    }
}
