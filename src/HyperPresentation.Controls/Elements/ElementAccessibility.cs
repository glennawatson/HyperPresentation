// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Hosting;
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

    /// <summary>The identifiers of the parts of elements that expose them, made when a reader asks for the tree.</summary>
    private readonly AccessibleParts _parts = new();

    /// <summary>Signals what changed.</summary>
    private readonly Signal<AccessibleChange> _changes = new();

    /// <summary>The host.</summary>
    private readonly ElementHost _host;

    /// <summary>What readers have been told and what has changed since.</summary>
    private readonly AccessibleTracker _tracker = new();

    /// <summary>The words in status bars and information bars.</summary>
    private readonly AccessibleLiveRegions _live = new();

    /// <summary>The window element's number.</summary>
    private readonly int _windowId;

    /// <summary>The dialog, popup and toast last seen over the window.</summary>
    private OverlaySet _toldOverlays;

    /// <summary>The window's states when last told.</summary>
    private AccessibleStates _toldWindowStates;

    /// <summary>The window's title when last told.</summary>
    private string _toldTitle;

    /// <summary>The last identifier allocated across the window and every mounted tree.</summary>
    private int _lastId;

    /// <summary>One once the tree has been disposed.</summary>
    private int _disposed;

    /// <summary>The element the keyboard was on when last told.</summary>
    private IElement? _told;

    /// <summary>The element whose tooltip the reader has been told.</summary>
    private IElement? _toldTip;

    /// <summary>The tooltip the reader has been told, which differs from tab to tab of one element.</summary>
    private string _toldTipText = string.Empty;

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
        RootId = NextId();
        _windowId = NextId();
        _toldTitle = host.Title;
        _toldWindowStates = AccessibleShell.WindowStates(host) & ~AccessibleStates.Active;
        _ = IdOf(host.Content);
    }

    /// <summary>Gets the application element's number. Its only child is the window, whose children are the elements.</summary>
    public int RootId { get; }

    /// <inheritdoc/>
    public int FocusedId => FocusElement is { } focused ? FocusId(focused) : -1;

    /// <inheritdoc/>
    public IObservable<AccessibleChange> Changes => _changes;

    /// <summary>Gets or sets the context of the thread the app runs on, or <see langword="null"/> when whoever reads the tree is on it.</summary>
    internal WindowSynchronizationContext? Context { get; set; }

    /// <summary>Gets the menu item, tab header, or control that currently owns focus.</summary>
    private IElement? FocusElement => _host.MenuFocus ?? (_host.Focused is TabView { SelectedPage: { } page } ? page : _host.Focused);

    /// <summary>
    /// Gets a value indicating whether something reads the window, so an app is not asked to read its sheets for nothing. A tree that is
    /// not on a window's bridge is read by whoever made it.
    /// </summary>
    private bool IsRead => _host.Platform is not { } window || window.Accessibility is { IsAssistiveTechnologyActive: true };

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

        if (host.HoverCard is { } card)
        {
            tree.AttachBranch(card, false);
        }

        return tree;
    }

    /// <summary>Gets the role of an element, with what the app says about it.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The role.</returns>
    public static AccessibleRole RoleOf(IElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return ElementHints.RoleOf(element, OwnRoleOf(element));
    }

    /// <inheritdoc/>
    public AccessibleNode? Get(int id)
    {
        if (id == RootId)
        {
            return AccessibleShell.Application(_host, RootId, _windowId);
        }

        if (id == _windowId)
        {
            return Remembered(AccessibleShell.Window(_host, _windowId, RootId, WindowChildren()));
        }

        if (_canvases.TryAddress(id, out var address))
        {
            return AccessibleShell.OnScreen(_host, _canvases.Get(address));
        }

        if (_parts.TryAddress(id, out var part))
        {
            return Remembered(AccessibleShell.OnScreen(_host, PartNode(id, part))!);
        }

        return ElementOf(id) is { } element ? Remembered(AccessibleShell.OnScreen(_host, NodeOf(element))!) : null;
    }

    /// <summary>Sets the number of a slider, spin box or other element whose value is a range.</summary>
    /// <param name="id">The element's number.</param>
    /// <param name="value">The new number.</param>
    /// <returns>Whether the value was set.</returns>
    public bool SetValue(int id, double value) => _canvases.TryAddress(id, out var address)
        ? ElementInput.IsUsable(address.Mount.Canvas) && address.Mount.Tree.SetValue(address.Id, value)
        : ElementOf(id) is { } element && AccessibleValues.Set(element, value);

    /// <inheritdoc/>
    public int HitTest(int x, int y)
    {
        var origin = _host.Platform?.ScreenOrigin ?? default;
        var hit = HitWithin(x - origin.X, y - origin.Y);
        if (hit >= 0)
        {
            return hit;
        }

        return AccessibleShell.Covers(AccessibleShell.Window(_host, _windowId, RootId, []).Bounds, x, y) ? _windowId : -1;
    }

    /// <inheritdoc/>
    public bool DoAction(int id, int action) => _canvases.TryAddress(id, out var address)
        ? ElementInput.IsUsable(address.Mount.Canvas) && address.Mount.Tree.DoAction(address.Id, action)
        : DoOwnedAction(id, action);

    /// <inheritdoc/>
    public bool Focus(int id) => _canvases.TryAddress(id, out var address) ? FocusCanvas(address) : FocusOwned(id);

    /// <inheritdoc/>
    public bool SetCaret(int id, int offset)
    {
        if (_canvases.TryAddress(id, out var address))
        {
            return ElementInput.IsUsable(address.Mount.Canvas) && address.Mount.Tree.SetCaret(address.Id, offset);
        }

        var element = ElementOf(id);
        if (element is SheetView { Reader: { } reader } sheets)
        {
            return reader.MoveCaret(sheets.CurrentSheet, offset);
        }

        if (element is not TextField field)
        {
            return false;
        }

        field.MoveCaret(offset);
        return true;
    }

    /// <inheritdoc/>
    public AccessibleBounds? CaretBoundsOf(int id)
    {
        if (CaretPlaceOf(ElementOf(id)) is not { } caret)
        {
            return null;
        }

        var origin = _host.Platform?.ScreenOrigin ?? default;
        return new(
            (int)Math.Round(caret.X) + origin.X,
            (int)Math.Round(caret.Y) + origin.Y,
            Math.Max(1, (int)Math.Round(caret.Width)),
            (int)Math.Round(caret.Height));
    }

    /// <summary>Tells screen readers what changed since the last call. The host's painter calls it after each frame.</summary>
    public void Sync()
    {
        // The window becomes active before the keyboard's place is told: a reader ignores what a window in the background says.
        var activated = SyncWindow();
        var focused = FocusElement;
        var inner = SubFocusOf(focused);
        var moved = activated || focused != _told || inner != _toldCanvasFocus;
        if (!moved)
        {
            TouchChangedFocus(focused, inner);
        }

        SyncOverlays();
        foreach (var id in _tracker.TakeTouched())
        {
            SyncNode(id, true);
        }

        _live.Announce(this);
        AnnounceToolTip();
        if (moved)
        {
            ReportFocus(focused, inner);
        }
    }

    /// <summary>Marks an element whose properties changed, to be compared at the next frame.</summary>
    /// <param name="element">The element.</param>
    public void Touch(IElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        TouchKnown(element);
        if (element.Parent is { } parent)
        {
            TouchKnown(parent);
        }

        _live.Touch(element);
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
        _parts.Clear();
        _tracker.Clear();
        _live.Clear();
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

        _live.Attach(element);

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
    public void Announce(string message) => _changes.OnNext(new(AccessibleChangeKind.Announcement, _windowId, null, null) { Message = message });

    /// <summary>Gets the role an element has by its kind.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The role.</returns>
    private static AccessibleRole OwnRoleOf(IElement element) => element switch
    {
        Dialog => AccessibleRole.Dialog,
        MenuBar => AccessibleRole.MenuBar,
        Menu => AccessibleRole.Menu,
        MenuItem { IsSeparator: true } => AccessibleRole.Separator,
        MenuItem => AccessibleRole.MenuItem,
        TabView => AccessibleRole.TabList,
        TabPage => AccessibleRole.TabItem,
        Group or ColorEditor or MediaPlayer => AccessibleRole.Group,
        StatusBar => AccessibleRole.StatusBar,
        MediaBar => AccessibleRole.ToolBar,
        IPanel => ElementKinds.Role(element) ?? AccessibleRole.Panel,
        Label { Kind: Painting.LabelKind.Heading or Painting.LabelKind.Title } => AccessibleRole.Heading,
        Label => AccessibleRole.Label,
        Button => AccessibleRole.Button,
        CheckBox => AccessibleRole.CheckBox,
        RadioButton => AccessibleRole.RadioButton,
        _ => FieldRoleOf(element),
    };

    /// <summary>Gets an element's heading level: the app's, else one for a title, two for a heading, none for anything else.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The level, or 0.</returns>
    private static int HeadingLevel(IElement element) => element switch
    {
        Label { AccessibleHeadingLevel: > 0 and var given } => given,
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

    /// <summary>Gets the name a reader speaks for an element: the app's, else the element's own.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The name.</returns>
    private static string NameOf(IElement element) => Said(element.ElementState.Hints.Name) ?? OwnNameOf(element);

    /// <summary>Gets the name an element has by itself: its label, heading or chosen item.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The name.</returns>
    private static string OwnNameOf(IElement element) => element switch
    {
        Group group => group.Title,
        Dialog dialog => dialog.Title,
        MenuItem item => item.Access.Shown,
        TabView tabs => tabs.SelectedPage?.Header ?? tabs.ToolTip,
        TabPage page => page.Header,
        Label label => label.Text,
        Button button => string.IsNullOrEmpty(button.Text) ? button.ToolTip : button.Text,
        CheckBox check => check.Text,
        RadioButton radio => radio.Text,
        TextField field => FieldName(field),
        ComboBox combo => ElementHints.LabelBefore(combo)?.Text ?? combo.SelectedText,
        ListView list => ElementHints.LabelBefore(list)?.Text ?? list.ToolTip,
        _ => KindNameOf(element),
    };

    /// <summary>
    /// Gets the name of any other element. One that is set to something is named by the label before it, so its choice is not said
    /// twice. An element with no words of its own takes its tooltip, else it has no name: the name a layout gives an element is for code.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The name.</returns>
    private static string KindNameOf(IElement element) =>
        AccessibleValues.Of(element) is not null && ElementHints.LabelBefore(element) is { } label
            ? label.Text
            : Said(ElementKinds.NameOf(element)) ?? ElementHints.LabelBefore(element)?.Text ?? element.ToolTip;

    /// <summary>Gets the name of a text field: its hint, else the label before it, else its tooltip.</summary>
    /// <param name="field">The text field.</param>
    /// <returns>The name.</returns>
    private static string FieldName(TextField field) => field.Placeholder.Length > 0 ? field.Placeholder : ElementHints.LabelBefore(field)?.Text ?? field.ToolTip;

    /// <summary>Gets the label that gives a control its name, which readers can then find from it.</summary>
    /// <param name="element">The control.</param>
    /// <returns>The label, or <see langword="null"/> when the control is named another way.</returns>
    private static Label? NamingLabel(IElement element) =>
        ElementHints.LabelBefore(element) is { } label && string.Equals(label.Text, NameOf(element), StringComparison.Ordinal) ? label : null;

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
        TextField field => field.Composed.IsComposing ? field.Composed.Text : field.Text,
        Slider slider => slider.Value,
        ProgressBar progress => progress.Value,
        ComboBox combo => combo.SelectedIndex,
        TabView tabs => tabs.SelectedIndex,
        ListView list => list.SelectedIndex,
        _ => ElementKinds.ValueOf(element),
    };

    /// <summary>Gets a text field's text for a screen reader, with any composed text in it; a password's is dots.</summary>
    /// <param name="shown">What the field shows.</param>
    /// <returns>The text, cursor and selection.</returns>
    private static AccessibleText TextOf(ComposedText shown) =>
        new(shown.Text, shown.Caret, shown.SelectionStart, shown.SelectionStart + shown.SelectionLength);

    /// <summary>Gets the actions an element offers.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The actions' names.</returns>
    private static string[] ActionsOf(IElement element) => element switch
    {
        CheckBox or MenuItem { IsCheckable: true, HasSubmenu: false } => ActionSets.Toggle,

        // UI Automation says a submenu is there, open or shut, only for an item that offers to expand.
        MenuItem { HasSubmenu: true, Parent: not MenuBar } => ActionSets.ExpandOrClick,
        Button or MenuItem { IsHeading: false, IsSeparator: false } => ActionSets.Click,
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

    /// <summary>Gets the states of a part, but for whether the keyboard is on it.</summary>
    /// <param name="owner">The element.</param>
    /// <param name="part">The part.</param>
    /// <returns>The states.</returns>
    private static AccessibleStates PartStatesOf(IAccessibleParts owner, in AccessiblePart part)
    {
        var states = part.States;
        states |= owner.IsVisible ? AccessibleStates.Showing : AccessibleStates.None;
        states |= part.IsSelected ? AccessibleStates.Selected : AccessibleStates.None;
        if (!ElementInput.IsUsable(owner) || part.IsDisabled)
        {
            return states;
        }

        states |= AccessibleStates.Enabled;
        if (part.IsStatic)
        {
            return states;
        }

        // A part of a list can be chosen; one with a role of its own, such as a link, is pressed.
        states |= AccessibleStates.Focusable;
        return part.Role == AccessibleRole.Unknown ? states | AccessibleStates.Selectable : states;
    }

    /// <summary>Gets the actions a part offers.</summary>
    /// <param name="part">The part.</param>
    /// <returns>Opening or closing first for one that holds others, then choosing it.</returns>
    private static string[] PartActionsOf(in AccessiblePart part)
    {
        if (part.IsStatic)
        {
            return ActionSets.None;
        }

        if ((part.States & AccessibleStates.Expandable) != 0)
        {
            return (part.States & AccessibleStates.Expanded) != 0 ? ActionSets.CollapseOrClick : ActionSets.ExpandOrClick;
        }

        return part.IsCheckable ? ActionSets.Toggle : ActionSets.Click;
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
        TextField { Kind: TextFieldKind.Password } => AccessibleStates.Editable | AccessibleStates.Protected,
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

    /// <summary>Runs the default action of a part of an element, or of an ordinary control.</summary>
    /// <param name="id">The part's or control's identifier.</param>
    /// <param name="action">The action index.</param>
    /// <returns>Whether it took the action.</returns>
    private bool DoOwnedAction(int id, int action) => _parts.TryAddress(id, out var part)
        ? DoPartAction(part, action)
        : DoControlAction(ElementOf(id), action);

    /// <summary>Runs an action of a part: opening or closing it, else choosing it.</summary>
    /// <param name="address">The element and place.</param>
    /// <param name="action">The action index.</param>
    /// <returns>Whether it took the action.</returns>
    private bool DoPartAction(in PartAddress address, int action)
    {
        var owner = address.Owner;
        var actions = PartActionsOf(owner.DescribePart(_host.Look, address.Index));
        if ((uint)action >= (uint)actions.Length || !ElementInput.IsUsable(owner))
        {
            return false;
        }

        var expand = actions[action] == AccessibleActions.Expand;
        return expand || actions[action] == AccessibleActions.Collapse
            ? owner.ExpandPart(address.Index, expand)
            : owner.ChoosePart(_host, address.Index);
    }

    /// <summary>Gives the keyboard to a part of an element, or to an ordinary control.</summary>
    /// <param name="id">The part's or control's identifier.</param>
    /// <returns>Whether it took focus.</returns>
    private bool FocusOwned(int id) => _parts.TryAddress(id, out var part)
        ? FocusControl(part.Owner) && part.Owner.FocusPart(part.Index)
        : FocusControl(ElementOf(id));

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
            Button button when ElementToasts.IsAction(_host, button) => PressToast(button),
            Button button => Act(button.Click),
            MenuItem item => ActivateMenuItem(item),
            ToolButton tool => Act(tool.Click),
            TabPage page => ChooseTab(page),
            CheckBox check => Act(check.Toggle),
            RadioButton radio => Act(radio.Choose),
            TileView { IsMultiSelect: true } tiles => Act(tiles.ToggleCurrent),
            _ => false,
        };
    }

    /// <summary>Presses the shown toast's action, which takes the toast down.</summary>
    /// <param name="action">The action's button.</param>
    /// <returns><see langword="true"/>.</returns>
    private bool PressToast(Button action)
    {
        ElementToasts.Press(_host, action);
        return true;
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

    /// <summary>Speaks a tooltip as it appears under the pointer, once for each time it is shown.</summary>
    private void AnnounceToolTip()
    {
        if (!_host.ToolTipShown || _host.Hovered is not { } tipped || ElementToolTips.TextOf(tipped) is not { Length: > 0 } tip)
        {
            _toldTip = null;
            return;
        }

        if (tipped == _toldTip && tip == _toldTipText)
        {
            return;
        }

        _toldTip = tipped;
        _toldTipText = tip;
        Announce(tip);
    }

    /// <summary>Gets whether a menu item's submenu is open.</summary>
    /// <param name="item">The item.</param>
    /// <returns>Whether it is open.</returns>
    private bool IsOpenSubmenu(MenuItem item)
    {
        for (var i = 0; i < _host.Menus.Count; i++)
        {
            if (_host.Menus[i].Source == item)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets the expanded or selected state of the corresponding control.</summary>
    /// <param name="element">The element.</param>
    /// <returns>Any additional state.</returns>
    private AccessibleStates AdditionalStates(IElement element) => element switch
    {
        ComboBox when _host.OpenList == element => AccessibleStates.Expanded,
        TabPage { Parent: TabView tabs } page when page == tabs.SelectedPage => AccessibleStates.Selected,
        CalendarView { Range: { } span } calendar when span.Contains(calendar.Current) => AccessibleStates.Selected,

        // UI Automation reads a radio button's mark from its selection.
        RadioButton { IsChecked: true } => AccessibleStates.Selected,
        MenuItem { HasSubmenu: true, Parent: not MenuBar } item => IsOpenSubmenu(item)
            ? AccessibleStates.Expandable | AccessibleStates.Expanded
            : AccessibleStates.Expandable,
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
        _parts.Forget(element);
        _live.Forget(element);
        lock (_idGate)
        {
            if (_ids.Remove(element, out var id))
            {
                _ = _elements.Remove(id);
                _tracker.Forget(id);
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

    /// <summary>Gets focus within a canvas or an element with parts, or the identifier of the focused control itself.</summary>
    /// <param name="focused">The focused host element.</param>
    /// <returns>The window-wide identifier.</returns>
    private int FocusId(IElement focused) => SubFocusOf(focused) is >= 0 and var id ? id : IdOf(focused);

    /// <summary>Gets the node inside an element that has the keyboard: a canvas's mounted node or the part of an element with parts.</summary>
    /// <param name="focused">The focused host element, if any.</param>
    /// <returns>The window-wide identifier, or -1 when the keyboard is on the element itself.</returns>
    private int SubFocusOf(IElement? focused)
    {
        Prepare(focused);
        return focused switch
        {
            Canvas canvas => _canvases.FocusOf(canvas),
            IAccessibleParts { FocusedPart: >= 0 and var part } parts => _parts.IdOf(this, parts, part),
            _ => -1,
        };
    }

    /// <summary>Checks membership after a popup or other branch with a placement parent has closed.</summary>
    /// <param name="element">The element to mount.</param>
    /// <returns>Whether the element belongs to the published tree.</returns>
    private bool IsAttached(IElement element)
    {
        var at = element;
        while (at != _host.Content && at != _host.Dialog && at != _host.Popup && at != _host.HoverCard)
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
    /// <param name="innerFocus">The mounted node or part with focus, or -1.</param>
    private void ReportFocus(IElement? focused, int innerFocus)
    {
        _told = focused;
        _toldCanvasFocus = innerFocus;
        Remember(focused);
        if (focused is null)
        {
            return;
        }

        // Asked for as a reader would, so that later frames are compared with what it was told here.
        var node = Get(innerFocus) ?? Get(IdOf(focused))!;
        _changes.OnNext(new(AccessibleChangeKind.Focus, node.Id, null, node));
    }

    /// <summary>Describes an element for a reader.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The node.</returns>
    private AccessibleNode NodeOf(IElement element)
    {
        Prepare(element);
        var bounds = BoundsOf(element);
        var set = SetOf(element);
        var name = NameOf(element);
        var ownDescription = ElementMediaBars.DescriptionOf(element) ?? ElementMediaPlayers.DescriptionOf(element) ?? SheetReadings.DescriptionOf(element);
        var description = ElementHints.DescriptionOf(element, ownDescription ?? element.ToolTip);
        return new(
            IdOf(element),
            ParentIdOf(element),
            RoleOf(element),
            name,
            string.Equals(name, description, StringComparison.Ordinal) ? string.Empty : description,
            StatesOf(element),
            new((int)Math.Round(bounds.X), (int)Math.Round(bounds.Y), (int)Math.Round(bounds.Width), (int)Math.Round(bounds.Height)),
            ChildrenOf(element),
            HeadingLevel(element),
            set.Position,
            set.Size,
            ElementHints.LandmarkOf(element),
            ActionsOf(element),
            element switch
            {
                TextField field => TextOf(field.Composed),
                SheetView sheets => SheetReadings.TextOf(sheets),
                _ => null,
            },
            0)
        {
            Value = AccessibleValues.Of(element),
            Hint = element.ElementState.Hints.Hint,
            Identifier = element.Name,
            Keys = ElementHints.KeysOf(_host, element),
            LabelledBy = NamingLabel(element) is { } label ? IdOf(label) : -1,
            LabelFor = ElementHints.NamedBy(element) is { } named && NamingLabel(named) == element ? IdOf(named) : -1,
        };
    }

    /// <summary>Gets the box of an element's caret.</summary>
    /// <param name="element">The element, if it still exists.</param>
    /// <returns>The box in the window, or <see langword="null"/> when it has no caret.</returns>
    private LayoutRect? CaretPlaceOf(IElement? element) => element switch
    {
        TextField field => ElementInputMethod.CaretBoundsOf(_host.Look, field),
        SheetView sheets => SheetReadings.CaretOf(sheets),
        _ => null,
    };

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
        IAccessibleParts parts => _parts.IdsOf(this, parts),
        _ => null,
    };

    /// <summary>Describes a part of an element for a reader.</summary>
    /// <param name="id">The part's identifier.</param>
    /// <param name="address">The element and place.</param>
    /// <returns>The node.</returns>
    private AccessibleNode PartNode(int id, in PartAddress address)
    {
        var owner = address.Owner;
        var part = owner.DescribePart(_host.Look, address.Index);
        var hasOwnRole = part.Role != AccessibleRole.Unknown;
        var states = PartStatesOf(owner, part);
        states |= FocusElement == owner && owner.FocusedPart == address.Index ? AccessibleStates.Focused : AccessibleStates.None;
        var bounds = part.Bounds;
        return new(
            id,
            IdOf(owner),
            hasOwnRole ? part.Role : owner.PartRole,
            part.Name,
            part.Description,
            states,
            new((int)Math.Round(bounds.X), (int)Math.Round(bounds.Y), (int)Math.Round(bounds.Width), (int)Math.Round(bounds.Height)),
            [],
            part.HeadingLevel,
            hasOwnRole ? part.Position : address.Index + 1,
            hasOwnRole ? part.SetSize : owner.PartCount,
            string.Empty,
            (states & AccessibleStates.Enabled) != 0 ? PartActionsOf(part) : ActionSets.None,
            part.Text,
            0);
    }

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
            if (panel.Children[i].IsVisible && ElementPanels.Shows(panel, panel.Children[i]) && !ElementHints.IsLeftOut(panel.Children[i]))
            {
                ids.Add(IdOf(panel.Children[i]));
            }
        }

        return [.. ids];
    }

    /// <summary>Gets the Back row when this panel is the current replacement popup.</summary>
    /// <param name="panel">The panel.</param>
    /// <returns>The Back row, or null.</returns>
    private MenuItem? BackFor(IPanel panel) => _host.IsMenuOpen && _host.Menus[^1].Source == panel ? _host.Menus[^1].Back : null;

    /// <summary>Gets the element at a point of the window's own coordinates.</summary>
    /// <param name="x">The horizontal place.</param>
    /// <param name="y">The vertical place.</param>
    /// <returns>The element's number, or -1.</returns>
    private int HitWithin(int x, int y)
    {
        var hit = _host.IsMenuOpen ? ElementMenus.Hit(_host, x, y) : TabHeaderAt(ElementInput.HitTest(_host, x, y), x);
        if (hit is Canvas canvas && _canvases.Hit(canvas, x, y) is >= 0 and var id)
        {
            return id;
        }

        Prepare(hit);
        if (hit is IAccessibleParts parts && parts.PartAt(_host.Look, x, y) is >= 0 and var part)
        {
            return _parts.IdOf(this, parts, part);
        }

        return hit is null ? -1 : IdOf(ElementHints.Seen(hit));
    }

    /// <summary>Tells readers that the window gained or lost the keyboard, or was renamed.</summary>
    /// <returns><see langword="true"/> when the window has just become the active one.</returns>
    private bool SyncWindow()
    {
        var states = AccessibleShell.WindowStates(_host);
        var title = _host.Title;
        var renamed = !string.Equals(title, _toldTitle, StringComparison.Ordinal);
        if (states == _toldWindowStates && !renamed)
        {
            return false;
        }

        var after = AccessibleShell.Window(_host, _windowId, RootId, []);
        var before = after with { States = _toldWindowStates, Name = _toldTitle };
        var activated = (states & ~_toldWindowStates & AccessibleStates.Active) != 0;
        _toldWindowStates = states;
        _toldTitle = title;
        if (renamed)
        {
            _changes.OnNext(new(AccessibleChangeKind.Name, _windowId, before, after));
        }

        if (before.States != states)
        {
            _changes.OnNext(new(AccessibleChangeKind.States, _windowId, before, after));
        }

        return activated;
    }

    /// <summary>Gets the numbers of the window's children: its contents and then what lies over them.</summary>
    /// <returns>The numbers.</returns>
    private int[] WindowChildren()
    {
        var elements = new List<IElement> { _host.Content };
        AccessibleOverlays.AddTo(_host, elements);
        var ids = new int[elements.Count];
        for (var i = 0; i < ids.Length; i++)
        {
            ids[i] = IdOf(elements[i]);
        }

        return ids;
    }

    /// <summary>Gets the number of an element's parent: its panel, or the window for the contents and for overlays.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The number.</returns>
    private int ParentIdOf(IElement element) =>
        element.Parent is { } parent && element != _host.Content && !AccessibleOverlays.IsOverlay(_host, element) ? IdOf(parent) : _windowId;

    /// <summary>Records a node a reader is being given, so a later frame can tell how it differs.</summary>
    /// <param name="node">The node.</param>
    /// <returns>The same node.</returns>
    private AccessibleNode Remembered(AccessibleNode node)
    {
        _tracker.Record(node);
        return node;
    }

    /// <summary>
    /// Marks the element the keyboard is on when its state or value differs without it having said so, as when the host opens
    /// its drop-down list.
    /// </summary>
    /// <param name="focused">The element.</param>
    /// <param name="inner">The focused descendant of a mounted canvas, which tells its own changes.</param>
    private void TouchChangedFocus(IElement? focused, int inner)
    {
        if (focused is null || (focused is Canvas && inner >= 0) || (StatesOf(focused) == _toldStates && Equals(ValueOf(focused), _toldValue)))
        {
            return;
        }

        Remember(focused);
        _tracker.Touch(IdOf(focused));
    }

    /// <summary>
    /// Has a sheet view read the sheet it shows, when something reads the window and the sheet has not been read yet. The app is asked on
    /// the window thread, so a reader on a thread of its own is told once the sheet has been read.
    /// </summary>
    /// <param name="element">The element asked about, if any.</param>
    private void Prepare(IElement? element)
    {
        if (element is not SheetView view || SheetReadings.IsCurrent(view) || !IsRead)
        {
            return;
        }

        if (Context is { } context && context.Thread != Environment.CurrentManagedThreadId)
        {
            context.Post(ReadPosted, view);
            return;
        }

        SheetReadings.Read(view);
    }

    /// <summary>Reads a sheet a reader asked about from another thread, and tells it what the sheet says.</summary>
    /// <param name="state">The sheet view.</param>
    private void ReadPosted(object? state)
    {
        var view = (SheetView)state!;
        SheetReadings.Read(view);
        TouchKnown(view);
        Sync();
    }

    /// <summary>Marks an element to be compared, when it has a number.</summary>
    /// <param name="element">The element.</param>
    private void TouchKnown(IElement element)
    {
        int id;
        lock (_idGate)
        {
            if (!_ids.TryGetValue(element, out id))
            {
                return;
            }
        }

        _tracker.Touch(id);
    }

    /// <summary>Marks the window when something opened or closed over it, which changes its children.</summary>
    private void SyncOverlays()
    {
        var overlays = new OverlaySet(_host.Dialog, _host.Popup, _host.HoverCard, _host.Toast, _host.Menus.Count);
        if (overlays == _toldOverlays)
        {
            return;
        }

        _toldOverlays = overlays;
        _tracker.Touch(_windowId);
    }

    /// <summary>Tells readers how a node differs from what they were told, and which children came and went.</summary>
    /// <param name="id">The node's number.</param>
    /// <param name="withChildren">Whether the node's parts are compared too.</param>
    private void SyncNode(int id, bool withChildren)
    {
        if (_tracker.Told(id) is not { } before || Get(id) is not { } after)
        {
            return;
        }

        var differed = AccessibleDifferences.Compare(before, after, _changes);
        var children = before.Children.AsSpan().SequenceEqual(after.Children);
        if (!children)
        {
            SyncChildren(before, after);
        }

        if (!withChildren || (!differed && children))
        {
            return;
        }

        // A choice moving within a list changes its rows, which are not elements and so are never marked themselves.
        foreach (var child in after.Children)
        {
            SyncNode(child, false);
        }
    }

    /// <summary>Tells readers which children left a node and which joined it.</summary>
    /// <param name="before">What they were told.</param>
    /// <param name="after">What is so now.</param>
    private void SyncChildren(AccessibleNode before, AccessibleNode after)
    {
        foreach (var child in before.Children)
        {
            if (Array.IndexOf(after.Children, child) >= 0)
            {
                continue;
            }

            var gone = _tracker.Told(child) ?? (before with { Id = child, ParentId = before.Id });
            _changes.OnNext(new(AccessibleChangeKind.Removed, child, gone, null));
        }

        foreach (var child in after.Children)
        {
            if (Array.IndexOf(before.Children, child) >= 0 || Get(child) is not { } joined)
            {
                continue;
            }

            _changes.OnNext(new(AccessibleChangeKind.Added, child, null, joined));
        }
    }

    /// <summary>What lies over the window.</summary>
    /// <param name="Dialog">The open dialog.</param>
    /// <param name="Popup">The open popup.</param>
    /// <param name="HoverCard">The card that takes no input.</param>
    /// <param name="Toast">The toast.</param>
    /// <param name="Menus">How many menus are open.</param>
    private readonly record struct OverlaySet(Dialog? Dialog, IElement? Popup, Popover? HoverCard, object? Toast, int Menus);
}
