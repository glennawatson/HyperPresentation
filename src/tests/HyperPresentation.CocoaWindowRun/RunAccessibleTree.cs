// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Accessibility;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.CocoaWindowRun;

/// <summary>An accessible tree the run program builds in several shapes, so the bridge meets every kind of node it handles.</summary>
internal sealed class RunAccessibleTree : IAccessibleTree, IDisposable
{
    /// <summary>The application's id.</summary>
    internal const int ApplicationId = 1;

    /// <summary>The window's id.</summary>
    internal const int WindowId = 2;

    /// <summary>The document's id.</summary>
    internal const int DocumentId = 3;

    /// <summary>The check box's id.</summary>
    internal const int CheckBoxId = 5;

    /// <summary>The radio button's id.</summary>
    internal const int RadioId = 6;

    /// <summary>The name the document has.</summary>
    internal const string DocumentName = "Run page";

    /// <summary>The button's id.</summary>
    internal const int ButtonId = 11;

    /// <summary>The slider's id.</summary>
    internal const int SliderId = 12;

    /// <summary>The id of the field of three lines.</summary>
    internal const int LinesId = 13;

    /// <summary>The text of the field of three lines.</summary>
    internal const string Lines = "one\ntwo\nthree";

    /// <summary>The slider's value, which one step up or down moves to the numbers beside it.</summary>
    internal const double SliderValue = 5;

    /// <summary>The amount one step moves the slider.</summary>
    internal const double SliderStep = 1;

    /// <summary>The slider's highest value.</summary>
    private const double SliderMaximum = 10;

    /// <summary>The paragraph's id.</summary>
    private const int ParagraphId = 4;

    /// <summary>The switch's id.</summary>
    private const int SwitchId = 7;

    /// <summary>The multi-line field's id.</summary>
    private const int NotesId = 8;

    /// <summary>The expandable item's id.</summary>
    private const int BranchId = 9;

    /// <summary>The expandable item's child's id.</summary>
    private const int LeafId = 10;

    /// <summary>The first id of the chain of nested nodes that goes deeper than the bridge publishes.</summary>
    private const int ChainStart = 100;

    /// <summary>How many nodes are in the chain.</summary>
    private const int ChainLength = 70;

    /// <summary>An id no node has, which the document lists among its children.</summary>
    private const int MissingId = 999;

    /// <summary>Where the caret is in the multi-line field.</summary>
    private const int NotesCaret = 2;

    /// <summary>The width of every node.</summary>
    private const int Width = 400;

    /// <summary>The height of every node.</summary>
    private const int Height = 30;

    /// <summary>The nodes by id.</summary>
    private readonly Dictionary<int, AccessibleNode> _nodes = [];

    /// <summary>The actions VoiceOver carried out, as the node's id and the action's index.</summary>
    private readonly List<int[]> _actions = [];

    /// <summary>The values VoiceOver set, as the node's id and the number.</summary>
    private readonly List<double[]> _values = [];

    /// <summary>Initializes a new instance of the <see cref="RunAccessibleTree"/> class.</summary>
    private RunAccessibleTree()
    {
    }

    /// <inheritdoc/>
    public int RootId => ApplicationId;

    /// <inheritdoc/>
    public int FocusedId { get; set; } = CheckBoxId;

    /// <summary>Gets the actions VoiceOver carried out, as the node's id and the action's index.</summary>
    internal IReadOnlyList<int[]> Actions => _actions;

    /// <summary>Gets the values VoiceOver set, as the node's id and the number.</summary>
    internal IReadOnlyList<double[]> Values => _values;

    /// <summary>Gets the changes, which the run program sends.</summary>
    internal Signal<AccessibleChange> Changes { get; } = new();

    /// <inheritdoc/>
    IObservable<AccessibleChange> IAccessibleTree.Changes => Changes;

    /// <inheritdoc/>
    public void Dispose() => Changes.Dispose();

    /// <inheritdoc/>
    public AccessibleNode? Get(int id) => _nodes.GetValueOrDefault(id);

    /// <inheritdoc/>
    public int HitTest(int x, int y) => -1;

    /// <inheritdoc/>
    public bool DoAction(int id, int action)
    {
        _actions.Add([id, action]);
        return _nodes.TryGetValue(id, out var node) && action < node.Actions.Length;
    }

    /// <inheritdoc/>
    public bool Focus(int id) => _nodes.ContainsKey(id);

    /// <inheritdoc/>
    public bool SetCaret(int id, int offset) => false;

    /// <inheritdoc/>
    public bool SetValue(int id, double value)
    {
        _values.Add([id, value]);
        return true;
    }

    /// <summary>Makes a tree with a page of every kind of node: text, a check box, a radio button, a switch, a multi-line field, an expandable item and a deep chain.</summary>
    /// <returns>The tree.</returns>
    internal static RunAccessibleTree Full()
    {
        RunAccessibleTree tree = new();
        int[] children = [ParagraphId, CheckBoxId, RadioId, SwitchId, NotesId, BranchId, ChainStart, MissingId, ButtonId, SliderId, LinesId];
        tree.Add(ApplicationId, AccessibleRole.Application, [WindowId], AccessibleStates.Enabled);
        tree.Add(WindowId, AccessibleRole.Window, [DocumentId], AccessibleStates.Enabled);
        tree.Add(DocumentId, AccessibleRole.Document, children, AccessibleStates.Enabled, DocumentName, new("Page text", 0, 0, 0), "About the page");
        tree.Add(ParagraphId, AccessibleRole.Paragraph, [], AccessibleStates.Enabled);
        tree.Add(CheckBoxId, AccessibleRole.CheckBox, [], AccessibleStates.Enabled | AccessibleStates.Checked | AccessibleStates.Focused, "Check", null, "Tick it");
        tree.Add(RadioId, AccessibleRole.RadioButton, [], AccessibleStates.Enabled | AccessibleStates.Selected);
        tree.Add(SwitchId, AccessibleRole.ToggleButton, [], AccessibleStates.Enabled);
        tree.Add(NotesId, AccessibleRole.Edit, [], AccessibleStates.Enabled | AccessibleStates.MultiLine, "Notes", new("Some notes", NotesCaret, 0, 0), string.Empty);
        tree.Add(BranchId, AccessibleRole.TreeItem, [LeafId], AccessibleStates.Enabled | AccessibleStates.Expandable | AccessibleStates.Expanded);
        tree.Add(LeafId, AccessibleRole.TreeItem, [], AccessibleStates.Enabled);
        tree.AddAdjustable(ButtonId, AccessibleRole.Button, "Go", [AccessibleActions.Click], null);
        tree.AddAdjustable(SliderId, AccessibleRole.Slider, "Level", [], new(string.Empty, SliderValue, 0, SliderMaximum, SliderStep));
        AccessibleText lines = new(Lines, Lines.IndexOf("two", StringComparison.Ordinal), -1, -1);
        tree.Add(LinesId, AccessibleRole.Edit, [], AccessibleStates.Enabled | AccessibleStates.MultiLine, "Field of lines", lines, string.Empty);
        for (var id = ChainStart; id < ChainStart + ChainLength; id++)
        {
            tree.Add(id, AccessibleRole.Group, id + 1 < ChainStart + ChainLength ? [id + 1] : [], AccessibleStates.Enabled);
        }

        return tree;
    }

    /// <summary>Makes a tree that is only an application with no window.</summary>
    /// <returns>The tree.</returns>
    internal static RunAccessibleTree ApplicationOnly()
    {
        RunAccessibleTree tree = new();
        tree.Add(ApplicationId, AccessibleRole.Application, [], AccessibleStates.Enabled);
        return tree;
    }

    /// <summary>Makes a tree with a window that holds nothing.</summary>
    /// <returns>The tree.</returns>
    internal static RunAccessibleTree EmptyWindow()
    {
        RunAccessibleTree tree = new();
        tree.Add(ApplicationId, AccessibleRole.Application, [WindowId], AccessibleStates.Enabled);
        tree.Add(WindowId, AccessibleRole.Window, [], AccessibleStates.Enabled);
        return tree;
    }

    /// <summary>Makes a tree whose document has no text, so the bridge publishes an empty value for it.</summary>
    /// <returns>The tree.</returns>
    internal static RunAccessibleTree TextlessDocument()
    {
        RunAccessibleTree tree = new();
        tree.Add(ApplicationId, AccessibleRole.Application, [WindowId], AccessibleStates.Enabled);
        tree.Add(WindowId, AccessibleRole.Window, [DocumentId], AccessibleStates.Enabled);
        tree.Add(DocumentId, AccessibleRole.Document, [], AccessibleStates.Enabled);
        return tree;
    }

    /// <summary>Makes a tree that has no application node.</summary>
    /// <returns>The tree.</returns>
    internal static RunAccessibleTree Nothing() => new();

    /// <summary>Adds a node named after its id.</summary>
    /// <param name="id">The id.</param>
    /// <param name="role">The role.</param>
    /// <param name="children">The children's ids.</param>
    /// <param name="states">The states.</param>
    private void Add(int id, AccessibleRole role, int[] children, AccessibleStates states) => Add(id, role, children, states, $"Node {id}", null, string.Empty);

    /// <summary>Adds a node.</summary>
    /// <param name="id">The id.</param>
    /// <param name="role">The role.</param>
    /// <param name="children">The children's ids.</param>
    /// <param name="states">The states.</param>
    /// <param name="name">The name.</param>
    /// <param name="text">The text, or <see langword="null"/>.</param>
    /// <param name="description">The description.</param>
    private void Add(int id, AccessibleRole role, int[] children, AccessibleStates states, string name, AccessibleText? text, string description) =>
        _nodes[id] = new(id, -1, role, name, description, states, new(0, id, Width, Height), children, 0, 0, 0, string.Empty, [], text, 0);

    /// <summary>Adds a leaf with actions and a value.</summary>
    /// <param name="id">The id.</param>
    /// <param name="role">The role.</param>
    /// <param name="name">The name.</param>
    /// <param name="actions">The names of the node's actions.</param>
    /// <param name="value">The value, or <see langword="null"/>.</param>
    private void AddAdjustable(int id, AccessibleRole role, string name, string[] actions, AccessibleValue? value) =>
        _nodes[id] = new(id, -1, role, name, string.Empty, AccessibleStates.Enabled, new(0, id, Width, Height), [], 0, 0, 0, string.Empty, actions, null, 0) { Value = value };
}
