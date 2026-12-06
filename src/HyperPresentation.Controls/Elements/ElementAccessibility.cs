// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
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
    private readonly Dictionary<Element, int> _ids = [];

    /// <summary>The elements by id.</summary>
    private readonly Dictionary<int, Element> _elements = [];

    /// <summary>Signals what changed.</summary>
    private readonly Signal<AccessibleChange> _changes = new();

    /// <summary>The host.</summary>
    private readonly ElementHost _host;

    /// <summary>The element the keyboard was on when last told.</summary>
    private Element? _told;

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
    public int FocusedId => FocusElement is { } focused ? IdOf(focused) : -1;

    /// <inheritdoc/>
    public IObservable<AccessibleChange> Changes => _changes;

    /// <summary>Gets the menu item, tab header, or control that currently owns focus.</summary>
    private Element? FocusElement => _host.MenuFocus ?? (_host.Focused is TabView { SelectedPage: { } page } ? page : _host.Focused);

    /// <summary>Publishes a host's tree. The host's frames tell readers what changed from then on.</summary>
    /// <param name="host">The host.</param>
    /// <returns>The tree to attach to the window's accessibility bridge.</returns>
    public static ElementAccessibility Attach(ElementHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        var tree = new ElementAccessibility(host);
        host.Reader = tree;
        return tree;
    }

    /// <inheritdoc/>
    public AccessibleNode? Get(int id) => _elements.TryGetValue(id, out var element) ? NodeOf(element) : null;

    /// <inheritdoc/>
    public int HitTest(int x, int y)
    {
        var hit = _host.IsMenuOpen ? ElementMenus.Hit(_host, x, y) : TabHeaderAt(ElementInput.HitTest(_host, x, y), x);
        return hit is null ? -1 : IdOf(hit);
    }

    /// <inheritdoc/>
    public bool DoAction(int id, int action)
    {
        if (!_elements.TryGetValue(id, out var element) || action != 0 || !ElementInput.IsUsable(element))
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

    /// <inheritdoc/>
    public bool Focus(int id)
    {
        if (!_elements.TryGetValue(id, out var element))
        {
            return false;
        }

        if (element is TabPage { Parent: TabView tabs } page && ChooseTab(page))
        {
            _host.Focus(tabs);
            return true;
        }

        if (!ElementInput.IsFocusable(element))
        {
            return false;
        }

        _host.Focus(element);
        return true;
    }

    /// <inheritdoc/>
    public bool SetCaret(int id, int offset)
    {
        if (!_elements.TryGetValue(id, out var element) || element is not TextField field)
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
        if (focused != _told)
        {
            _told = focused;
            Remember(focused);
            if (focused is not null)
            {
                var node = NodeOf(focused);
                _changes.OnNext(new(AccessibleChangeKind.Focus, node.Id, null, node));
            }

            return;
        }

        if (focused is null)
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
        if (_host.Reader == this)
        {
            _host.Reader = null;
        }

        _changes.OnCompleted();
        _changes.Dispose();
    }

    /// <summary>Gets the role of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The role.</returns>
    internal static AccessibleRole RoleOf(Element element) => element switch
    {
        Dialog => AccessibleRole.Dialog,
        MenuBar => AccessibleRole.MenuBar,
        Menu => AccessibleRole.Menu,
        MenuItem => AccessibleRole.MenuItem,
        TabView => AccessibleRole.TabList,
        TabPage => AccessibleRole.TabItem,
        Group => AccessibleRole.Group,
        Panel => AccessibleRole.Panel,
        Label { Kind: Painting.LabelKind.Heading or Painting.LabelKind.Title } => AccessibleRole.Heading,
        Label => AccessibleRole.Label,
        Button => AccessibleRole.Button,
        CheckBox => AccessibleRole.CheckBox,
        RadioButton => AccessibleRole.RadioButton,
        _ => FieldRoleOf(element),
    };

    /// <summary>Has screen readers speak words that appear without the keyboard moving, such as a toast.</summary>
    /// <param name="message">The words.</param>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal void Announce(string message) => _changes.OnNext(new(AccessibleChangeKind.Announcement, RootId, null, null) { Message = message });

    /// <summary>Gets an element's heading level: one for a title, two for a heading, none for anything else.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The level, or 0.</returns>
    private static int HeadingLevel(Element element) => element switch
    {
        Label { Kind: Painting.LabelKind.Title } => 1,
        Label { Kind: Painting.LabelKind.Heading } => SectionLevel,
        _ => 0,
    };

    /// <summary>Gets the role of a field, slider, bar, combo box or separator.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The role.</returns>
    private static AccessibleRole FieldRoleOf(Element element) => element switch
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
    private static string NameOf(Element element) => element switch
    {
        Group group => group.Title,
        Dialog dialog => dialog.Title,
        MenuItem item => item.Text,
        TabView tabs => tabs.SelectedPage?.Header ?? tabs.Name,
        TabPage page => page.Header,
        Label label => label.Text,
        Button button => string.IsNullOrEmpty(button.Text) ? button.ToolTip : button.Text,
        CheckBox check => check.Text,
        RadioButton radio => radio.Text,
        TextField field => field.Placeholder,
        ComboBox combo => combo.SelectedText,
        ListView list => list.SelectedIndex >= 0 ? list.Items[list.SelectedIndex] : list.Name,
        _ => ElementKinds.NameOf(element) ?? element.Name,
    };

    /// <summary>Gets the value a reader follows for an element, to notice when it changes.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The text, level or choice, or <see langword="null"/>.</returns>
    private static object? ValueOf(Element element) => element switch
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
    private static string[] ActionsOf(Element element) => element switch
    {
        Button or MenuItem { IsHeading: false } => ActionSets.Click,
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
    private static SetPlace SetOf(Element element)
    {
        if (element is not RadioButton radio || radio.Parent is not Panel panel)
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
    private static AccessibleStates KindStatesOf(Element element) => element switch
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
    private static bool IsFocusable(Element element) => ElementInput.IsFocusable(element) || (element is TabPage { Parent: TabView } && ElementInput.IsUsable(element));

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
    private Element? TabHeaderAt(Element? hit, int x) => hit is TabView tabs && TabStrip.TabAt(_host.Look, tabs, x) is >= 0 and var index
        ? tabs.Children[index]
        : hit;

    /// <summary>Gets an element's states.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The states.</returns>
    private AccessibleStates StatesOf(Element element)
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
    private bool IsShowing(Element element) => element.IsVisible && (element is not TabPage { Parent: TabView } || BoundsOf(element).Width > 0);

    /// <summary>Gets the expanded or selected state of the corresponding control.</summary>
    /// <param name="element">The element.</param>
    /// <returns>Any additional state.</returns>
    private AccessibleStates AdditionalStates(Element element) => element switch
    {
        ComboBox when _host.OpenList == element => AccessibleStates.Expanded,
        TabPage { Parent: TabView tabs } page when page == tabs.SelectedPage => AccessibleStates.Selected,
        _ => AccessibleStates.None,
    };

    /// <summary>Remembers what was told of an element.</summary>
    /// <param name="element">The element, or <see langword="null"/>.</param>
    private void Remember(Element? element)
    {
        _toldStates = element is null ? AccessibleStates.None : StatesOf(element);
        _toldValue = element is null ? null : ValueOf(element);
    }

    /// <summary>Gets an element's id, giving it one the first time.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The id.</returns>
    private int IdOf(Element element)
    {
        if (_ids.TryGetValue(element, out var id))
        {
            return id;
        }

        id = _ids.Count + 1;
        _ids.Add(element, id);
        _elements.Add(id, element);
        return id;
    }

    /// <summary>Describes an element for a reader.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The node.</returns>
    private AccessibleNode NodeOf(Element element)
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
    private LayoutRect BoundsOf(Element element) => element switch
    {
        MenuItem item when _host.IsMenuOpen => ElementMenus.AccessibleBounds(_host, item),
        TabPage { Parent: TabView tabs } page => TabStrip.VisibleTabBounds(_host.Look, tabs, TabStrip.IndexOf(tabs, page)),
        _ => element.Bounds,
    };

    /// <summary>Gets the special child list for an element, such as a date picker's open calendar.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The ids, empty when nothing is open, or <see langword="null"/> for an element with ordinary children.</returns>
    private int[]? OnlyChild(Element element) => element switch
    {
        TabPage { Parent: TabView tabs } page when page != tabs.SelectedPage => [],
        DatePicker picker => _host.Popup == picker.Picker ? [IdOf(picker.Picker)] : [],
        TextField { Suggestions.Count: > 0 } field => _host.Popup == field.SuggestionList ? [IdOf(field.SuggestionList)] : [],
        _ => null,
    };

    /// <summary>Gets the ids of a panel's shown children.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The ids, empty for an element that is not a panel.</returns>
    private int[] ChildrenOf(Element element)
    {
        if (OnlyChild(element) is { } only)
        {
            return only;
        }

        if (element is not Panel panel || !ElementPanels.IsOpen(panel))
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
            if (panel.Children[i].IsVisible)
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
    private MenuItem? BackFor(Panel panel) => _host.IsMenuOpen && _host.Menus[^1].Source == panel ? _host.Menus[^1].Back : null;
}
