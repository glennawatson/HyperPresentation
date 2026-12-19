// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.InteropServices;
using HyperPresentation.Core.Accessibility;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>
/// A tree of two windows whose answers a test sets, and whose changes a test publishes, so every branch of a UI Automation provider can be
/// reached. The first window holds a button, a check box, a text box with a caret, an expandable item and a selectable item.
/// </summary>
[DebuggerDisplay("ScriptedUiaTree: {Nodes.Count} elements")]
internal sealed class ScriptedUiaTree : IAccessibleTree, IDisposable
{
    /// <summary>The number of the application.</summary>
    internal const int ApplicationId = 0;

    /// <summary>The number of the first window.</summary>
    internal const int WindowId = 1;

    /// <summary>The number of the button.</summary>
    internal const int ButtonId = 2;

    /// <summary>The number of the check box.</summary>
    internal const int CheckBoxId = 3;

    /// <summary>The number of the text box.</summary>
    internal const int EditId = 4;

    /// <summary>The number of the expandable item.</summary>
    internal const int ExpandId = 5;

    /// <summary>The number of the selectable item.</summary>
    internal const int ListItemId = 6;

    /// <summary>The number of the second window.</summary>
    internal const int OtherWindowId = 7;

    /// <summary>The number of the button in the second window.</summary>
    internal const int OtherButtonId = 8;

    /// <summary>The number no element has.</summary>
    internal const int MissingId = 99;

    /// <summary>The number of the first window as the operating system knows it.</summary>
    internal const long WindowNumber = 4242;

    /// <summary>The number of the second window as the operating system knows it.</summary>
    internal const long OtherWindowNumber = 5252;

    /// <summary>The text of the text box.</summary>
    internal const string EditText = "Hello world";

    /// <summary>The offset of the caret in the text box.</summary>
    internal const int Caret = 5;

    /// <summary>Tells the runtime to make the exception from the code alone, not from an error another call left on the thread.</summary>
    private const nint IgnoreErrorInfo = -1;

    /// <summary>The HRESULT of an element that went away.</summary>
    private const uint GoneCode = 0x80040201;

    /// <summary>The left edge of every element.</summary>
    private const int Left = 10;

    /// <summary>The top edge of every element.</summary>
    private const int Top = 20;

    /// <summary>The width of every element.</summary>
    private const int Width = 300;

    /// <summary>The height of every element.</summary>
    private const int Height = 40;

    /// <summary>How many times each element was asked for.</summary>
    private readonly ConcurrentDictionary<int, int> _lookups = new();

    /// <summary>Initializes a new instance of the <see cref="ScriptedUiaTree"/> class.</summary>
    internal ScriptedUiaTree() => Nodes = Build();

    /// <inheritdoc/>
    public int RootId => ApplicationId;

    /// <inheritdoc/>
    public int FocusedId { get; set; } = -1;

    /// <inheritdoc/>
    public IObservable<AccessibleChange> Changes => Published;

    /// <summary>Gets the stream the tests publish changes on.</summary>
    internal Signal<AccessibleChange> Published { get; } = new();

    /// <summary>Gets the elements by number.</summary>
    internal Dictionary<int, AccessibleNode> Nodes { get; }

    /// <summary>Gets or sets the element a hit test finds.</summary>
    internal int HitResult { get; set; } = -1;

    /// <summary>Gets or sets a value indicating whether an action succeeds.</summary>
    internal bool ActionSucceeds { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether moving the focus succeeds.</summary>
    internal bool FocusSucceeds { get; set; } = true;

    /// <summary>Gets the number of the action last asked for, or -1.</summary>
    internal int LastAction { get; private set; } = -1;

    /// <summary>Gets the element the focus was last moved to, or -1.</summary>
    internal int LastFocus { get; private set; } = -1;

    /// <summary>Gets the offset the caret was last set to, or -1.</summary>
    internal int LastCaret { get; private set; } = -1;

    /// <summary>Gets or sets the box every element gives for its caret, or <see langword="null"/>.</summary>
    internal AccessibleBounds? CaretBox { get; set; }

    /// <summary>Gets or sets a value indicating whether a number is taken.</summary>
    internal bool TakesNumbers { get; set; }

    /// <summary>Gets the elements asking for which fails the way a client or element that went away does.</summary>
    internal HashSet<int> FailingIds { get; } = [];

    /// <inheritdoc/>
    public AccessibleNode? Get(int id)
    {
        _ = _lookups.AddOrUpdate(id, 1, static (_, count) => count + 1);
        return FailingIds.Contains(id) ? throw Marshal.GetExceptionForHR(unchecked((int)GoneCode), IgnoreErrorInfo)! : Nodes.GetValueOrDefault(id);
    }

    /// <inheritdoc/>
    public int HitTest(int x, int y) => HitResult;

    /// <inheritdoc/>
    public bool DoAction(int id, int action)
    {
        LastAction = action;
        return ActionSucceeds;
    }

    /// <inheritdoc/>
    public bool Focus(int id)
    {
        LastFocus = id;
        return FocusSucceeds;
    }

    /// <inheritdoc/>
    public bool SetCaret(int id, int offset)
    {
        LastCaret = offset;
        return true;
    }

    /// <inheritdoc/>
    public AccessibleBounds? CaretBoundsOf(int id) => CaretBox;

    /// <inheritdoc/>
    public bool SetValue(int id, double value) => TakesNumbers;

    /// <inheritdoc/>
    public void Dispose() => Published.Dispose();

    /// <summary>Counts how many times an element was asked for.</summary>
    /// <param name="id">The element's number.</param>
    /// <returns>The number of times.</returns>
    internal int LookupsOf(int id) => _lookups.GetValueOrDefault(id);

    /// <summary>Makes the elements of the two windows.</summary>
    /// <returns>The elements by number.</returns>
    private static Dictionary<int, AccessibleNode> Build()
    {
        const AccessibleStates shown = AccessibleStates.Enabled | AccessibleStates.Showing;
        return new()
        {
            [ApplicationId] = Make(ApplicationId, -1, AccessibleRole.Application, "App", AccessibleStates.None, [WindowId, OtherWindowId], []),
            [WindowId] = Make(WindowId, ApplicationId, AccessibleRole.Window, "Window", shown, [ButtonId, CheckBoxId, EditId, ExpandId, ListItemId], []) with { WindowNumber = WindowNumber },
            [ButtonId] = Make(ButtonId, WindowId, AccessibleRole.Button, "Save", shown | AccessibleStates.Focusable, [], [AccessibleActions.Click]),
            [CheckBoxId] = Make(CheckBoxId, WindowId, AccessibleRole.CheckBox, "Remember", shown | AccessibleStates.Checked, [], [AccessibleActions.Toggle]),
            [EditId] = Make(EditId, WindowId, AccessibleRole.Edit, "Name", shown | AccessibleStates.Editable, [], []) with { Text = new(EditText, Caret, -1, -1) },
            [ExpandId] = Make(ExpandId, WindowId, AccessibleRole.TreeItem, "Branch", shown | AccessibleStates.Expandable, [], [AccessibleActions.Expand, AccessibleActions.Collapse]),
            [ListItemId] = Make(ListItemId, WindowId, AccessibleRole.ListItem, "Item", shown | AccessibleStates.Selected, [], [AccessibleActions.Select]),
            [OtherWindowId] = Make(OtherWindowId, ApplicationId, AccessibleRole.Window, "Other", AccessibleStates.Enabled, [OtherButtonId], []) with { WindowNumber = OtherWindowNumber },
            [OtherButtonId] = Make(OtherButtonId, OtherWindowId, AccessibleRole.Button, "Other button", AccessibleStates.Enabled, [], [AccessibleActions.Click]),
        };
    }

    /// <summary>Makes an element.</summary>
    /// <param name="id">The number.</param>
    /// <param name="parent">The parent's number.</param>
    /// <param name="role">The role.</param>
    /// <param name="name">The name.</param>
    /// <param name="states">The states.</param>
    /// <param name="children">The children's numbers.</param>
    /// <param name="actions">The actions.</param>
    /// <returns>The element.</returns>
    private static AccessibleNode Make(int id, int parent, AccessibleRole role, string name, AccessibleStates states, int[] children, string[] actions) => new(
        id,
        parent,
        role,
        name,
        string.Empty,
        states,
        new(Left, Top, Width, Height),
        children,
        0,
        0,
        0,
        string.Empty,
        actions,
        null,
        0);
}
