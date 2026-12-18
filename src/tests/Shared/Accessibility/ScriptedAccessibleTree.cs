// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Testing;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>
/// An accessible tree whose elements and changes a test scripts: an application with a window, a document page, a text box with a caret
/// and a selection, and a button with two actions. It records what the server asked it to do.
/// </summary>
[DebuggerDisplay("ScriptedAccessibleTree: {_nodes.Count} elements")]
internal sealed class ScriptedAccessibleTree : IAccessibleTree
{
    /// <summary>The number of the application.</summary>
    internal const int ApplicationId = 1;

    /// <summary>The number of the window.</summary>
    internal const int WindowId = 2;

    /// <summary>The number of the document page.</summary>
    internal const int PageId = 3;

    /// <summary>The number of the text box.</summary>
    internal const int EditId = 4;

    /// <summary>The number of the button.</summary>
    internal const int ButtonId = 5;

    /// <summary>The object path of the window.</summary>
    internal const string WindowPath = "/org/a11y/atspi/accessible/2";

    /// <summary>The object path of the document page.</summary>
    internal const string PagePath = "/org/a11y/atspi/accessible/3";

    /// <summary>The object path of the text box.</summary>
    internal const string EditPath = "/org/a11y/atspi/accessible/4";

    /// <summary>The object path of the button.</summary>
    internal const string ButtonPath = "/org/a11y/atspi/accessible/5";

    /// <summary>The object path of an element the tree does not have.</summary>
    internal const string MissingPath = "/org/a11y/atspi/accessible/99";

    /// <summary>The text in the text box.</summary>
    internal const string EditText = "Hello world. Second sentence here.\nNext line";

    /// <summary>The number of characters in the text box.</summary>
    internal const int EditTextLength = 44;

    /// <summary>The left edge of the window on the screen.</summary>
    internal const int WindowX = 100;

    /// <summary>The top edge of the window on the screen.</summary>
    internal const int WindowY = 50;

    /// <summary>The caret offset in the text box.</summary>
    internal const int CaretOffset = 5;

    /// <summary>The width of the window.</summary>
    private const int WindowWidth = 400;

    /// <summary>The height of the window.</summary>
    private const int WindowHeight = 300;

    /// <summary>The distance of the text box from the window's edges.</summary>
    private const int EditInset = 10;

    /// <summary>The top of the button below the window's top.</summary>
    private const int ButtonTop = 100;

    /// <summary>The width of the application's area.</summary>
    private const int ApplicationWidth = 800;

    /// <summary>The height of the application's area.</summary>
    private const int ApplicationHeight = 600;

    /// <summary>The width of the text box.</summary>
    private const int EditWidth = 200;

    /// <summary>The height of the text box.</summary>
    private const int EditHeight = 40;

    /// <summary>The width of the button.</summary>
    private const int ButtonWidth = 80;

    /// <summary>The height of the button.</summary>
    private const int ButtonHeight = 30;

    /// <summary>The elements by number.</summary>
    private readonly Dictionary<int, AccessibleNode> _nodes = [];

    /// <summary>Carries the changes a test publishes.</summary>
    private readonly Signal<AccessibleChange> _changes = new();

    /// <summary>Initializes a new instance of the <see cref="ScriptedAccessibleTree"/> class.</summary>
    internal ScriptedAccessibleTree()
    {
        AccessibleBounds windowArea = new(WindowX, WindowY, WindowWidth, WindowHeight);
        Put(Make(ApplicationId, -1, AccessibleRole.Application, AccessibleStates.Enabled, new(0, 0, ApplicationWidth, ApplicationHeight), [WindowId]) with { Name = "App" });
        Put(Make(WindowId, ApplicationId, AccessibleRole.Window, AccessibleStates.Enabled | AccessibleStates.Active, windowArea, [PageId]) with { Name = "Window", Description = "The window" });
        Put(Make(PageId, WindowId, AccessibleRole.Document, AccessibleStates.Enabled | AccessibleStates.Showing, windowArea, [EditId, ButtonId]) with { Name = "Page" });
        AccessibleBounds editArea = new(WindowX + EditInset, WindowY + EditInset, EditWidth, EditHeight);
        const AccessibleStates editStates =AccessibleStates.Enabled | AccessibleStates.Editable | AccessibleStates.Focusable;
        Put(Make(EditId, PageId, AccessibleRole.Edit, editStates, editArea, []) with { Name = "Edit", Actions = ["click"], Text = new(EditText, CaretOffset, 0, CaretOffset) });
        AccessibleBounds buttonArea = new(WindowX + EditInset, WindowY + ButtonTop, ButtonWidth, ButtonHeight);
        Put(Make(ButtonId, PageId, AccessibleRole.Button, AccessibleStates.Enabled | AccessibleStates.Showing, buttonArea, []) with { Name = "OK", Actions = ["press", "long press"] });
    }

    /// <inheritdoc/>
    public int RootId => ApplicationId;

    /// <inheritdoc/>
    public int FocusedId => EditId;

    /// <inheritdoc/>
    public IObservable<AccessibleChange> Changes => ChangesFault is { } fault ? throw fault : _changes;

    /// <summary>Gets the element and action last asked for, as <c>element:action</c>, or <see langword="null"/>.</summary>
    internal string? LastAction { get; private set; }

    /// <summary>Gets the element last asked to take focus, or -1.</summary>
    internal int LastFocus { get; private set; } = -1;

    /// <summary>Gets the offset the caret was last asked to move to, or -1.</summary>
    internal int LastCaret { get; private set; } = -1;

    /// <summary>Gets the number an element was last asked to take, or <see langword="null"/>.</summary>
    internal double? LastValue { get; private set; }

    /// <summary>Gets or sets the box of the text field's caret, or <see langword="null"/> when it has none.</summary>
    internal AccessibleBounds? Caret { get; set; }

    /// <summary>Gets or sets the error reading an element throws, as a tree that fails does.</summary>
    internal Exception? Fault { get; set; }

    /// <summary>Gets or sets what asking for the changes throws, so a server can be made to fail as it starts.</summary>
    internal Exception? ChangesFault { get; set; }

    /// <inheritdoc/>
    public AccessibleNode? Get(int id) => Fault is { } fault ? throw fault : _nodes.GetValueOrDefault(id);

    /// <inheritdoc/>
    public int HitTest(int x, int y) => AccessibleHits.Last(_nodes.Values, x, y);

    /// <inheritdoc/>
    public bool DoAction(int id, int action)
    {
        LastAction = $"{id}:{action}";
        return id == ButtonId;
    }

    /// <inheritdoc/>
    public bool Focus(int id)
    {
        LastFocus = id;
        return _nodes.ContainsKey(id);
    }

    /// <inheritdoc/>
    public bool SetCaret(int id, int offset)
    {
        LastCaret = offset;
        return id == EditId;
    }

    /// <inheritdoc/>
    public bool SetValue(int id, double value)
    {
        LastValue = value;
        return id == ButtonId;
    }

    /// <inheritdoc/>
    public AccessibleBounds? CaretBoundsOf(int id) => id == EditId ? Caret : null;

    /// <summary>Adds or replaces an element.</summary>
    /// <param name="node">The element.</param>
    internal void Put(AccessibleNode node) => _nodes[node.Id] = node;

    /// <summary>Removes every element.</summary>
    internal void Clear() => _nodes.Clear();

    /// <summary>Tells everyone following the tree about a change.</summary>
    /// <param name="change">The change.</param>
    internal void Publish(AccessibleChange change) => _changes.OnNext(change);

    /// <summary>Makes an element with the values most of the elements share.</summary>
    /// <param name="id">The element's number.</param>
    /// <param name="parent">The parent's number.</param>
    /// <param name="role">The role.</param>
    /// <param name="states">The states.</param>
    /// <param name="bounds">The box on the screen.</param>
    /// <param name="children">The numbers of the children.</param>
    /// <returns>The element.</returns>
    private static AccessibleNode Make(int id, int parent, AccessibleRole role, AccessibleStates states, AccessibleBounds bounds, int[] children) =>
        new(id, parent, role, string.Empty, string.Empty, states, bounds, children, 0, 0, 0, string.Empty, [], null, 0);
}
