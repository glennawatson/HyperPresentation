// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Layout;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Publishes a host's element tree to screen readers: attach it to a window's accessibility bridge and Orca, Narrator, NVDA and
/// VoiceOver read the same controls the window draws, with their roles, names, states and actions. Each frame the host draws,
/// the tree tells the reader what changed: the keyboard's place, and the state and text of the control it is on. A frame where
/// nothing changed costs a few comparisons and allocates nothing. Make one with <see cref="Attach"/>.
/// </summary>
[DebuggerDisplay("ElementAccessibility: {_ids.Count} elements")]
public sealed class ElementAccessibility : IAccessibleTree, IDisposable
{
    /// <summary>The heading level of a heading label: a section heading under the window's title.</summary>
    private const int SectionLevel = 2;

    /// <summary>The ids given to elements so far.</summary>
    private readonly Dictionary<IElement, int> _ids = [];

    /// <summary>The elements by id.</summary>
    private readonly Dictionary<int, IElement> _elements = [];

    /// <summary>Guards native readers of the host element tables.</summary>
    private readonly Lock _idGate = new();

    /// <summary>The window's mounted canvas trees.</summary>
    private readonly CanvasAccessibility _canvases = new();

    /// <summary>Signals what changed.</summary>
    private readonly Signal<AccessibleChange> _changes = new();

    /// <summary>The host.</summary>
    private readonly ElementHost _host;

    /// <summary>The last identifier allocated across the window and every mounted tree.</summary>
    private int _lastId;

    /// <summary>One once the tree has been disposed.</summary>
    private int _disposed;

    /// <summary>The element the keyboard was on when last told.</summary>
    private IElement? _told;

    /// <summary>The focused descendant last reported for a mounted canvas.</summary>
    private int _toldCanvasFocus = -1;

    /// <summary>The state of that element when last told.</summary>
    private AccessibleStates _toldStates;

    /// <summary>The text or value of that element when last told.</summary>
    private object? _toldValue;

    /// <summary>Initializes a new instance of the <see cref="ElementAccessibility"/> class.</summary>
    /// <param name="host">The host whose tree is published.</param>
    private ElementAccessibility(ElementHost host)
    {
        _host = host;
        RootId = IdOf(host.Content);
    }

    /// <inheritdoc/>
    public int RootId { get; }

    /// <inheritdoc/>
    public int FocusedId => FocusElement is { } focused ? FocusId(focused) : -1;

    /// <inheritdoc/>
    public IObservable<AccessibleChange> Changes => _changes;

    /// <summary>Gets the menu item, tab header, or control that currently owns focus.</summary>
    private IElement? FocusElement => _host.MenuFocus ?? (_host.Focused is TabView { SelectedPage: { } page } ? page : _host.Focused);

    /// <summary>Publishes a host's tree. The host's frames tell readers what changed from then on.</summary>
    /// <param name="host">The host.</param>
    /// <returns>The tree to attach to the window's accessibility bridge.</returns>
    public static ElementAccessibility Attach(ElementHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        var tree = new ElementAccessibility(host);
        host.Reader = tree;
        tree.AttachBranch(host.Content, false);
        if (host.Dialog is { } dialog)
        {
            tree.AttachBranch(dialog, false);
        }

        if (host.Popup is { } popup)
        {
            tree.AttachBranch(popup, false);
        }

        return tree;
    }

    /// <summary>Gets the role of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The role.</returns>
    public static AccessibleRole RoleOf(IElement element) => element switch
    {
        Dialog => AccessibleRole.Dialog,
        MenuBar => AccessibleRole.MenuBar,
        Menu => AccessibleRole.Menu,
        MenuItem { IsSeparator: true } => AccessibleRole.Separator,
        MenuItem => AccessibleRole.MenuItem,
        TabView => AccessibleRole.TabList,
        TabPage => AccessibleRole.TabItem,
        Group => AccessibleRole.Group,
        IPanel => AccessibleRole.Panel,
        Label { Kind: Painting.LabelKind.Heading or Painting.LabelKind.Title } => AccessibleRole.Heading,
        Label => AccessibleRole.Label,
        Button => AccessibleRole.Button,
        CheckBox => AccessibleRole.CheckBox,
        RadioButton => AccessibleRole.RadioButton,
        _ => FieldRoleOf(element),
    };

    /// <inheritdoc/>
    public AccessibleNode? Get(int id)
    {
        if (_canvases.TryAddress(id, out var address))
        {
            return _canvases.Get(address);
        }

        return ElementOf(id) is { } element ? NodeOf(element) : null;
    }

    /// <inheritdoc/>
    public int HitTest(int x, int y)
    {
        var hit = _host.IsMenuOpen ? ElementMenus.Hit(_host, x, y) : TabHeaderAt(ElementInput.HitTest(_host, x, y), x);
        if (hit is Canvas canvas && _canvases.Hit(canvas, x, y) is >= 0 and var id)
        {
            return id;
        }

        return hit is null ? -1 : IdOf(hit);
    }

    /// <inheritdoc/>
    public bool DoAction(int id, int action) => _canvases.TryAddress(id, out var address)
        ? ElementInput.IsUsable(address.Mount.Canvas) && address.Mount.Tree.DoAction(address.Id, action)
        : DoControlAction(ElementOf(id), action);

    /// <inheritdoc/>
    public bool Focus(int id) => _canvases.TryAddress(id, out var address) ? FocusCanvas(address) : FocusControl(ElementOf(id));

    /// <inheritdoc/>
    public bool SetCaret(int id, int offset)
    {
        if (_canvases.TryAddress(id, out var address))
        {
            return ElementInput.IsUsable(address.Mount.Canvas) && address.Mount.Tree.SetCaret(address.Id, offset);
        }

        if (ElementOf(id) is not TextField field)
        {
            return false;
        }

        field.MoveCaret(offset);
        return true;
    }

    /// <summary>Tells screen readers what changed since the last call. The host's painter calls it after each frame.</summary>
    public void Sync()
    {
        var focused = FocusElement;
        var canvasFocus = focused is Canvas canvas ? _canvases.FocusOf(canvas) : -1;
        if (focused != _told || canvasFocus != _toldCanvasFocus)
        {
            ReportFocus(focused, canvasFocus);
            return;
        }

        if (focused is null || canvasFocus >= 0)
        {
            return;
        }

        var states = StatesOf(focused);
        var value = ValueOf(focused);
        if (states == _toldStates && Equals(value, _toldValue))
        {
            return;
        }

        var kind = states != _toldStates ? AccessibleChangeKind.States : AccessibleChangeKind.Text;
        Remember(focused);
        var current = NodeOf(focused);
        _changes.OnNext(new(kind, current.Id, null, current));
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        if (_host.Reader == this)
        {
            _host.Reader = null;
        }

        _canvases.Dispose();
        lock (_idGate)
        {
            _ids.Clear();
            _elements.Clear();
        }

        _told = null;
        _changes.OnCompleted();
        _changes.Dispose();
    }

    /// <summary>Registers any accessible canvas trees below a branch just added to the host.</summary>
    /// <param name="element">The new root of the branch.</param>
    /// <param name="announce">Whether to announce the mounted roots.</param>
    public void AttachBranch(IElement element, bool announce)
    {
        if (element is Canvas { AccessibleContent: { } content } canvas)
        {
            _canvases.Set(canvas, content, announce, this);
        }

        if (element is not IPanel panel)
        {
            return;
        }

        for (var i = 0; i < panel.Children.Count; i++)
        {
            AttachBranch(panel.Children[i], announce);
        }
    }

    /// <summary>Removes a branch and releases all its mounted sources without disposing app-owned trees.</summary>
    /// <param name="element">The detached branch.</param>
    public void DetachBranch(IElement element)
    {
        if (element is Canvas canvas)
        {
            _canvases.Set(canvas, null, true, this);
        }

        ForgetId(element);
        if (element is not IPanel panel)
        {
            return;
        }

        for (var i = 0; i < panel.Children.Count; i++)
        {
            DetachBranch(panel.Children[i]);
        }
    }

    /// <summary>Changes a canvas's app-owned subtree.</summary>
    /// <param name="canvas">The canvas.</param>
    /// <param name="tree">The replacement source, or null to remove it.</param>
    public void ChangeCanvas(Canvas canvas, IAccessibleTree? tree)
    {
        if (tree is not null && !IsAttached(canvas))
        {
            return;
        }

        _canvases.Set(canvas, tree, true, this);
    }

    /// <summary>Records the current canvas viewports after layout.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void UpdateCanvasViewports() => _canvases.UpdateViewports();

    /// <summary>Updates a canvas viewport after its internal scroll bars change.</summary>
    /// <param name="canvas">The canvas that changed.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void UpdateCanvasViewport(Canvas canvas) => _canvases.UpdateViewport(canvas);

    /// <summary>Forwards an app change after its identifiers and bounds have been translated.</summary>
    /// <param name="canvas">The canvas mounting the source.</param>
    /// <param name="change">The translated change.</param>
    public void PublishCanvasChange(Canvas canvas, AccessibleChange change)
    {
        if (Volatile.Read(ref _disposed) != 0)
        {
            return;
        }

        if (change.Kind == AccessibleChangeKind.Focus)
        {
            if (FocusElement != canvas)
            {
                return;
            }

            _told = canvas;
            _toldCanvasFocus = change.NodeId;
            Remember(canvas);
        }

        _changes.OnNext(change);
    }

    /// <summary>Allocates a new identifier that does not collide with any earlier identifier.</summary>
    /// <returns>The identifier.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int NextId() => Interlocked.Increment(ref _lastId);

    /// <summary>Gets or assigns an identifier to a host-owned element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The window-wide identifier.</returns>
    public int IdOf(IElement element)
    {
        lock (_idGate)
        {
            if (_ids.TryGetValue(element, out var id))
            {
                return id;
            }

            id = NextId();
            _ids.Add(element, id);
            _elements.Add(id, element);
            return id;
        }
    }

    /// <summary>Has screen readers speak words that appear without the keyboard moving, such as a toast.</summary>
    /// <param name="message">The words.</param>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public void Announce(string message) => _changes.OnNext(new(AccessibleChangeKind.Announcement, RootId, null, null) { Message = message });

    /// <summary>Gets an element's heading level: one for a title, two for a heading, none for anything else.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The level, or 0.</returns>
    private static int HeadingLevel(IElement element) => element switch
    {
        Label { Kind: Painting.LabelKind.Title } => 1,
        Label { Kind: Painting.LabelKind.Heading } => SectionLevel,
        _ => 0,
    };

    /// <summary>Gets the role of a field, slider, bar, combo box or separator.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The role.</returns>
    private static AccessibleRole FieldRoleOf(IElement element) => element switch
    {
        TextField => AccessibleRole.Edit,
        Slider => AccessibleRole.Slider,
        ProgressBar => AccessibleRole.ProgressBar,
        ComboBox => AccessibleRole.ComboBox,
        ListView => AccessibleRole.List,
        Separator => AccessibleRole.Separator,
        _ => ElementKinds.Role(element) ?? AccessibleRole.Unknown,
    };

    /// <summary>Gets the name a reader speaks for an element: its label, heading or chosen item.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The name.</returns>
    private static string NameOf(IElement element) => element switch
    {
        Group group => group.Title,
        Dialog dialog => dialog.Title,
        MenuItem item => item.Access.Shown,
        TabView tabs => tabs.SelectedPage?.Header ?? tabs.Name,
        TabPage page => page.Header,
        Label label => label.Text,
        Button button => string.IsNullOrEmpty(button.Text) ? button.ToolTip : button.Text,
        CheckBox check => check.Text,
        RadioButton radio => radio.Text,
        TextField field => FieldName(field),
        ComboBox combo => LabelBefore(combo) ?? combo.SelectedText,
        ListView list => list.SelectedIndex >= 0 ? list.Items[list.SelectedIndex] : list.Name,
        _ => Said(ElementKinds.NameOf(element)) ?? LabelBefore(element) ?? element.Name,
    };

    /// <summary>Gets the name of a text field: its hint, else the label before it, else its name.</summary>
    /// <param name="field">The text field.</param>
    /// <returns>The name.</returns>
    private static string FieldName(TextField field) => field.Placeholder.Length > 0 ? field.Placeholder : LabelBefore(field) ?? field.Name;

    /// <summary>
    /// Gets the text of the label just before a control in its panel, which names a control with no name of its own as a form's label
    /// names its field; <see langword="null"/> for an element that does not take the keyboard or has no label before it.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The label's text, or <see langword="null"/>.</returns>
    private static string? LabelBefore(IElement element)
    {
        if (element.Parent is not IPanel panel || !ElementInput.IsFocusable(element))
        {
            return null;
        }

        var children = panel.Children;
        for (var i = 1; i < children.Count; i++)
        {
            if (children[i] == element)
            {
                return children[i - 1] is Label { Text.Length: > 0 } label ? label.Text : null;
            }
        }

        return null;
    }

    /// <summary>Gets a name when it has text, so an empty name falls through to the next way of naming.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The name, or <see langword="null"/> when it is empty.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private static string? Said(string? name) => string.IsNullOrEmpty(name) ? null : name;

    /// <summary>Gets the value a reader follows for an element, to notice when it changes.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The text, level or choice, or <see langword="null"/>.</returns>
    private static object? ValueOf(IElement element) => element switch
    {
        TextField field => field.Text,
        Slider slider => slider.Value,
        ProgressBar progress => progress.Value,
        ComboBox combo => combo.SelectedIndex,
        TabView tabs => tabs.SelectedIndex,
        ListView list => list.SelectedIndex,
        _ => ElementKinds.ValueOf(element),
    };

    /// <summary>Gets the actions an element offers.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The actions' names.</returns>
    private static string[] ActionsOf(IElement element) => element switch
    {
        Button or MenuItem { IsHeading: false, IsSeparator: false } => ActionSets.Click,
        CheckBox => ActionSets.Toggle,
        RadioButton or TabPage => ActionSets.Select,
        _ => ElementKinds.Actions(element) ?? ActionSets.None,
    };

    /// <summary>Runs an action.</summary>
    /// <param name="action">The action.</param>
    /// <returns><see langword="true"/>.</returns>
    private static bool Act(Action action)
    {
        action();
        return true;
    }

    /// <summary>Gets a radio button's place among the options of its set, which readers speak as "2 of 3".</summary>
    /// <param name="element">The element.</param>
    /// <returns>The place and count, both 0 for any other element.</returns>
    private static SetPlace SetOf(IElement element)
    {
        if (element is not RadioButton radio || radio.Parent is not IPanel panel)
        {
            return default;
        }

        var position = 0;
        var size = 0;
        for (var i = 0; i < panel.Children.Count; i++)
        {
            if (panel.Children[i] is not RadioButton other || !string.Equals(other.GroupName, radio.GroupName, StringComparison.Ordinal))
            {
                continue;
            }

            size++;
            position = other == radio ? size : position;
        }

        return new(position, size);
    }

    /// <summary>Gets the states that come from an element's kind and value.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The states.</returns>
    private static AccessibleStates KindStatesOf(IElement element) => element switch
    {
        CheckBox { IsIndeterminate: true } => AccessibleStates.Indeterminate,
        CheckBox { IsChecked: true } or RadioButton { IsChecked: true } or MenuItem { IsChecked: true } => AccessibleStates.Checked,
        TextField { Kind: TextFieldKind.MultiLine } => AccessibleStates.Editable | AccessibleStates.MultiLine,
        TextField => AccessibleStates.Editable,
        Slider or ProgressBar => AccessibleStates.Horizontal,
        ComboBox => AccessibleStates.Expandable,
        Dialog => AccessibleStates.Modal,
        _ => ElementKinds.States(element),
    };

    /// <summary>Gets whether the element or tab header can be focused.</summary>
    /// <param name="element">The element.</param>
    /// <returns>Whether a screen reader can focus it.</returns>
    private static bool IsFocusable(IElement element) => ElementInput.IsFocusable(element) || (element is TabPage { Parent: TabView } && ElementInput.IsUsable(element));

    /// <summary>Runs the default action of an ordinary control.</summary>
    /// <param name="element">The control, if it still exists.</param>
    /// <param name="action">The action index.</param>
    /// <returns>Whether the control took the action.</returns>
    private bool DoControlAction(IElement? element, int action)
    {
        if (element is null || action != 0 || !ElementInput.IsUsable(element))
        {
            return false;
        }

        return element switch
        {
            Button button => Act(button.Click),
            MenuItem item => ActivateMenuItem(item),
            ToolButton tool => Act(tool.Click),
            TabPage page => ChooseTab(page),
            CheckBox check => Act(check.Toggle),
            RadioButton radio => Act(radio.Choose),
            _ => false,
        };
    }

    /// <summary>Gives the keyboard to a control or the tab strip holding its header.</summary>
    /// <param name="element">The element to focus.</param>
    /// <returns>Whether the element took focus.</returns>
    private bool FocusControl(IElement? element)
    {
        if (element is TabPage { Parent: TabView tabs } page && ChooseTab(page))
        {
            _host.Focus(tabs);
            return true;
        }

        if (element is null || !ElementInput.IsFocusable(element))
        {
            return false;
        }

        _host.Focus(element);
        return true;
    }

    /// <summary>Moves focus within the source and gives its canvas the host's keyboard focus.</summary>
    /// <param name="address">The mounted descendant.</param>
    /// <returns>Whether the source accepted focus.</returns>
    private bool FocusCanvas(in CanvasAccessibleId address)
    {
        var mount = address.Mount;
        if (!ElementInput.IsUsable(mount.Canvas) || !mount.Tree.Focus(address.Id) || !_canvases.IsCurrent(mount))
        {
            return false;
        }

        _host.Focus(mount.Canvas);
        return true;
    }

    /// <summary>Opens a menu title or activates an item in the visible menu.</summary>
    /// <param name="item">The item to activate.</param>
    /// <returns>Whether the item handled the action.</returns>
    private bool ActivateMenuItem(MenuItem item)
    {
        if (item is { Parent: MenuBar bar, HasSubmenu: true })
        {
            ElementMenus.OpenFromBar(_host, bar, item);
            return true;
        }

        return _host.IsMenuOpen ? ElementMenus.Activate(_host, item) : !item.HasSubmenu && !item.IsHeading && Act(item.Click);
    }

    /// <summary>Chooses a header and updates its visible bounds before returning to the screen reader.</summary>
    /// <param name="page">The header's page.</param>
    /// <returns>Whether the page can be selected.</returns>
    private bool ChooseTab(TabPage page)
    {
        if (page.Parent is not TabView tabs || !ElementInput.IsUsable(page))
        {
            return false;
        }

        tabs.Choose(TabStrip.IndexOf(tabs, page));
        _ = ElementLayout.Update(_host);
        return true;
    }

    /// <summary>Returns the tab header hit by the reader, using the strip's pointer geometry.</summary>
    /// <param name="hit">The element hit by the pointer rules.</param>
    /// <param name="x">The window x coordinate.</param>
    /// <returns>The header or the original element.</returns>
    private IElement? TabHeaderAt(IElement? hit, int x) => hit is TabView tabs && TabStrip.TabAt(_host.Look, tabs, x) is >= 0 and var index
        ? tabs.Children[index]
        : hit;

    /// <summary>Gets an element's states.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The states.</returns>
    private AccessibleStates StatesOf(IElement element)
    {
        var states = ElementInput.IsUsable(element) ? AccessibleStates.Enabled : AccessibleStates.None;
        states |= IsShowing(element) ? AccessibleStates.Showing : AccessibleStates.None;
        states |= IsFocusable(element) ? AccessibleStates.Focusable : AccessibleStates.None;
        states |= FocusElement == element ? AccessibleStates.Focused : AccessibleStates.None;
        states |= element is TextField { IsReadOnly: true } ? AccessibleStates.ReadOnly : AccessibleStates.None;
        states |= element is TextField { Error.Length: > 0 } ? AccessibleStates.Invalid : AccessibleStates.None;
        return states | KindStatesOf(element) | AdditionalStates(element);
    }

    /// <summary>Gets whether a tab or control appears in the visible tree.</summary>
    /// <param name="element">The element.</param>
    /// <returns>Whether it is showing.</returns>
    private bool IsShowing(IElement element) => element.IsVisible && (element is not TabPage { Parent: TabView } || BoundsOf(element).Width > 0);

    /// <summary>Gets the expanded or selected state of the corresponding control.</summary>
    /// <param name="element">The element.</param>
    /// <returns>Any additional state.</returns>
    private AccessibleStates AdditionalStates(IElement element) => element switch
    {
        ComboBox when _host.OpenList == element => AccessibleStates.Expanded,
        TabPage { Parent: TabView tabs } page when page == tabs.SelectedPage => AccessibleStates.Selected,
        _ => AccessibleStates.None,
    };

    /// <summary>Remembers what was told of an element.</summary>
    /// <param name="element">The element, or <see langword="null"/>.</param>
    private void Remember(IElement? element)
    {
        _toldStates = element is null ? AccessibleStates.None : StatesOf(element);
        _toldValue = element is null ? null : ValueOf(element);
    }

    /// <summary>Looks up an ordinary control by its window-wide identifier.</summary>
    /// <param name="id">The identifier.</param>
    /// <returns>The control, or null if it was removed.</returns>
    private IElement? ElementOf(int id)
    {
        lock (_idGate)
        {
            return _elements.GetValueOrDefault(id);
        }
    }

    /// <summary>Releases references and identifiers for a detached control.</summary>
    /// <param name="element">The detached control.</param>
    private void ForgetId(IElement element)
    {
        lock (_idGate)
        {
            if (_ids.Remove(element, out var id))
            {
                _ = _elements.Remove(id);
            }
        }

        if (_told != element)
        {
            return;
        }

        _told = null;
        _toldCanvasFocus = -1;
        Remember(null);
    }

    /// <summary>Gets focus within a canvas or the identifier of the focused control itself.</summary>
    /// <param name="focused">The focused host element.</param>
    /// <returns>The window-wide identifier.</returns>
    private int FocusId(IElement focused) => focused is Canvas canvas && _canvases.FocusOf(canvas) is >= 0 and var id ? id : IdOf(focused);

    /// <summary>Checks membership after a popup or other branch with a placement parent has closed.</summary>
    /// <param name="element">The element to mount.</param>
    /// <returns>Whether the element belongs to the published tree.</returns>
    private bool IsAttached(IElement element)
    {
        var at = element;
        while (at != _host.Content && at != _host.Dialog && at != _host.Popup)
        {
            if (at.Parent is not IPanel panel || !Panels.ContainsChild(panel, at))
            {
                return false;
            }

            at = panel;
        }

        return true;
    }

    /// <summary>Reports a focus change to an ordinary control or a mounted node.</summary>
    /// <param name="focused">The host element with focus.</param>
    /// <param name="canvasFocus">The mounted node with focus, or -1.</param>
    private void ReportFocus(IElement? focused, int canvasFocus)
    {
        _told = focused;
        _toldCanvasFocus = canvasFocus;
        Remember(focused);
        if (focused is null)
        {
            return;
        }

        var node = Get(canvasFocus) ?? NodeOf(focused);
        _changes.OnNext(new(AccessibleChangeKind.Focus, node.Id, null, node));
    }

    /// <summary>Describes an element for a reader.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The node.</returns>
    private AccessibleNode NodeOf(IElement element)
    {
        var bounds = BoundsOf(element);
        var set = SetOf(element);
        return new(
            IdOf(element),
            element.Parent is { } parent ? IdOf(parent) : -1,
            RoleOf(element),
            NameOf(element),
            element is TextField { Error.Length: > 0 } invalid ? invalid.Error : element.ToolTip,
            StatesOf(element),
            new((int)Math.Round(bounds.X), (int)Math.Round(bounds.Y), (int)Math.Round(bounds.Width), (int)Math.Round(bounds.Height)),
            ChildrenOf(element),
            HeadingLevel(element),
            set.Position,
            set.Size,
            string.Empty,
            ActionsOf(element),
            element is TextField field ? new(field.Shown, field.Caret, field.SelectionStart, field.SelectionStart + field.SelectionLength) : null,
            0);
    }

    /// <summary>Gets an element's visible box, using header bounds for tab pages.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The box.</returns>
    private LayoutRect BoundsOf(IElement element) => element switch
    {
        MenuItem item when _host.IsMenuOpen => ElementMenus.AccessibleBounds(_host, item),
        TabPage { Parent: TabView tabs } page => TabStrip.VisibleTabBounds(_host.Look, tabs, TabStrip.IndexOf(tabs, page)),
        _ => element.Bounds,
    };

    /// <summary>Gets the special child list for an element, such as a date picker's open calendar.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The ids, empty when nothing is open, or <see langword="null"/> for an element with ordinary children.</returns>
    private int[]? OnlyChild(IElement element) => element switch
    {
        TabPage { Parent: TabView tabs } page when page != tabs.SelectedPage => [],
        Canvas canvas => _canvases.RootOf(canvas) is >= 0 and var root ? [root] : [],
        DatePicker picker => _host.Popup == picker.Picker ? [IdOf(picker.Picker)] : [],
        TextField { Suggestions.Count: > 0 } field => _host.Popup == field.SuggestionList ? [IdOf(field.SuggestionList)] : [],
        _ => null,
    };

    /// <summary>Gets the ids of a panel's shown children.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The ids, empty for an element that is not a panel.</returns>
    private int[] ChildrenOf(IElement element)
    {
        if (OnlyChild(element) is { } only)
        {
            return only;
        }

        if (element is not IPanel panel || !ElementPanels.IsOpen(panel))
        {
            return [];
        }

        var ids = new List<int>(panel.Children.Count + 1);
        if (BackFor(panel) is { } back)
        {
            ids.Add(IdOf(back));
        }

        for (var i = 0; i < panel.Children.Count; i++)
        {
            if (panel.Children[i].IsVisible && ElementPanels.Shows(panel, panel.Children[i]))
            {
                ids.Add(IdOf(panel.Children[i]));
            }
        }

        if (element == _host.Content && _host.Dialog is { } dialog)
        {
            ids.Add(IdOf(dialog));
        }

        return [.. ids];
    }

    /// <summary>Gets the Back row when this panel is the current replacement popup.</summary>
    /// <param name="panel">The panel.</param>
    /// <returns>The Back row, or null.</returns>
    private MenuItem? BackFor(IPanel panel) => _host.IsMenuOpen && _host.Menus[^1].Source == panel ? _host.Menus[^1].Back : null;
}
