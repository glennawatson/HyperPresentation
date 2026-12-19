// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Rendering.Metal.ObjectiveC;
using HyperPresentation.Windowing.Accessibility;

namespace HyperPresentation.Platform.MacOS;

/// <summary>
/// Publishes the app to VoiceOver and other macOS assistive technology. The window's content view becomes the document, with
/// the page text as its value, and each block of the page becomes an accessibility element under it, so VoiceOver can read the page
/// and move by heading, list item, table cell and figure. Everything but <see cref="IsAssistiveTechnologyActive"/> runs on the
/// window thread.
/// </summary>
[DebuggerDisplay("MacAccessibilityBridge: VoiceOver {IsAssistiveTechnologyActive}")]
[SupportedOSPlatform("macos26.0")]
public sealed class MacAccessibilityBridge : IAccessibilityBridge
{
    /// <summary>The deepest a tree is published, which no real window comes near.</summary>
    private const int MostDepth = 64;

    /// <summary>The notification that tells VoiceOver the keyboard moved to another element.</summary>
    private const string FocusedElementChanged = "AXFocusedUIElementChanged";

    /// <summary>The value AppKit reads for a check box, radio button or switch that is on.</summary>
    private const nuint On = 1;

    /// <summary>The value AppKit reads for a check box, radio button or switch that is off.</summary>
    private const nuint Off = 0;

    /// <summary>
    /// The priority an announcement is posted with, <c>NSAccessibilityPriorityHigh</c> of <c>NSAccessibilityPriorityLevel</c>
    /// (NSAccessibilityConstants.h: low 10, medium 50, high 90). Without a priority VoiceOver may drop an announcement made while it speaks.
    /// </summary>
    private const nuint HighPriority = 90;

    /// <summary>Takes and gives back holds.</summary>
    private readonly ObjectiveCRuntimeHolds _holds = new();

    /// <summary>The tree being served.</summary>
    private IAccessibleTree? _tree;

    /// <summary>The subscription to the tree's changes.</summary>
    private IDisposable? _changes;

    /// <summary>The window's content view, which stands for the document, held while the bridge serves it.</summary>
    private ObjectiveCReference? _view;

    /// <summary>Whether the tree has been asked to build itself, which it does only for a reader.</summary>
    private bool _reading;

    /// <summary>The node VoiceOver was last told the keyboard moved to.</summary>
    private int _focusPosted = -1;

    /// <inheritdoc/>
    public bool IsAssistiveTechnologyActive
    {
        get
        {
            CocoaFrameworks.Load();
            var workspace = ObjectiveCMessages.Send(CocoaFrameworks.Class("NSWorkspace"u8).AsObject, CocoaSelectors.SharedWorkspace);
            return ObjectiveCMessages.SendBoolean(workspace, CocoaSelectors.IsVoiceOverEnabled);
        }
    }

    /// <summary>Gets the <c>NSNumber</c> class.</summary>
    private static ObjectiveCObject Numbers => CocoaFrameworks.Class("NSNumber"u8).AsObject;

    /// <inheritdoc/>
    public void Attach(IAccessibleTree tree)
    {
        ArgumentNullException.ThrowIfNull(tree);
        _changes?.Dispose();
        _tree = tree;
        _reading = false;
        _changes = tree.Changes.Subscribe(new ChangeObserver(this));
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _changes?.Dispose();
        _changes = null;
        _tree = null;
        _view?.Dispose();
        _view = null;
    }

    /// <summary>Tells the bridge which view stands for the document. Called once, right after the window is created.</summary>
    /// <param name="view">The window's content view.</param>
    public void AttachView(ObjectiveCObject view)
    {
        CocoaFrameworks.Load();
        _view?.Dispose();
        _view = ObjectiveCReference.Keep(_holds, view.ToPointer());
        ObjectiveCMessages.SendVoid(view, CocoaSelectors.SetAccessibilityElement, true);

        // The view is a group of the page's blocks. It is no text area: a text area must answer the text questions by line and range, which
        // the blocks that hold text do, so VoiceOver reads and moves through the text there.
        ObjectiveCMessages.SendVoid(view, CocoaSelectors.SetAccessibilityRole, CocoaFrameworks.AppKitConstant("NSAccessibilityGroupRole"));
    }

    /// <summary>Asks the tree to build itself once VoiceOver is on. The tree builds nothing until a reader asks, and VoiceOver reads what is published here instead of asking the tree.</summary>
    public void FollowVoiceOver()
    {
        // Asking AppKit whether VoiceOver is on is a message send, so it is asked only while there is a tree still to build.
        if (_reading || _tree is null)
        {
            return;
        }

        FollowVoiceOver(IsAssistiveTechnologyActive);
    }

    /// <summary>Asks the tree to build itself the first time a reader is on.</summary>
    /// <param name="readerOn">Whether VoiceOver or another reader is on.</param>
    public void FollowVoiceOver(bool readerOn)
    {
        if (_reading || _tree is not { } tree || !readerOn)
        {
            return;
        }

        _reading = true;
        _ = tree.Get(tree.RootId);
    }

    /// <summary>Carries out the default action of an element's node, as a press does.</summary>
    /// <param name="id">The node's number.</param>
    /// <returns>Whether the action was started.</returns>
    internal bool Press(int id)
    {
        if (_tree is not { } tree || tree.Get(id) is not { } node)
        {
            return false;
        }

        var action = MacElementActions.PressIndex(node.Actions);
        return action >= 0 && tree.DoAction(id, action);
    }

    /// <summary>Moves the value of an element's node one step.</summary>
    /// <param name="id">The node's number.</param>
    /// <param name="increase">Whether to move up; otherwise down.</param>
    /// <returns>Whether the value was set.</returns>
    internal bool Step(int id, bool increase) =>
        _tree is { } tree && tree.Get(id) is { } node && MacElementActions.TryStep(node.Value, increase, out var next) && tree.SetValue(id, next);

    /// <summary>Gets the text of an element's node.</summary>
    /// <param name="id">The node's number.</param>
    /// <returns>The text, or <see langword="null"/> when the node has none.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal string? TextOf(int id) => _tree?.Get(id)?.Text?.Value;

    /// <summary>Makes the autoreleased string of a range of an element's text.</summary>
    /// <param name="id">The node's number.</param>
    /// <param name="range">The range.</param>
    /// <returns>The string, or none when the range is not inside the text.</returns>
    internal ObjectiveCObject StringForRange(int id, CocoaRange range)
    {
        if (TextOf(id) is not { } text || MacTextQueries.StringForRange(text, range) is not { } part)
        {
            return default;
        }

        using var made = FoundationStrings.Create(_holds, part);
        if (made is null)
        {
            return default;
        }

        // The caller gets a string the autorelease pool frees, so the pool takes a hold of its own besides the one the reference gives back.
        _ = NativeMethods.Retain(made.Object.ToPointer());
        return ObjectiveCMessages.Send(made.Object, CocoaSelectors.Autorelease);
    }

    /// <summary>Gets the frame of a range of an element's text.</summary>
    /// <param name="id">The node's number.</param>
    /// <param name="range">The range.</param>
    /// <returns>The frame on the screen, in points; empty for a node that is gone.</returns>
    internal CoreGraphicsRect FrameForRange(int id, CocoaRange range)
    {
        if (_tree is not { } tree || _view is null || tree.Get(id) is not { } node)
        {
            return default;
        }

        // The tree knows where an element and its caret are, not where each character is, so a range gets the element's box.
        var bounds = MacElementActions.BoundsForRange(node.Bounds, tree.CaretBoundsOf(id), range.Length == 0);
        return ScreenFrame.Of(_view.Object).ToCocoa(bounds);
    }

    /// <summary>Gets the selection of an element's text.</summary>
    /// <param name="id">The node's number.</param>
    /// <returns>The range; an empty range at the start for a node with no text.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal CocoaRange SelectedTextRange(int id) => _tree?.Get(id)?.Text is { } text ? MacTextQueries.SelectedRange(text) : default;

    /// <summary>Finds the document element: the first child of the first window.</summary>
    /// <param name="tree">The tree.</param>
    /// <returns>The document, or <see langword="null"/> before the tree has one.</returns>
    private static AccessibleNode? FindDocument(IAccessibleTree tree)
    {
        var application = tree.Get(tree.RootId);
        var window = application is { Children.Length: > 0 } ? tree.Get(application.Children[0]) : null;
        return window is { Children.Length: > 0 } ? tree.Get(window.Children[0]) : null;
    }

    /// <summary>Makes the elements for some nodes and, under each, its children's, as deep as the tree goes.</summary>
    /// <param name="publishing">What the publishing shares.</param>
    /// <param name="ids">The nodes.</param>
    /// <param name="parent">The element or view they are under.</param>
    /// <param name="parentFrame">The parent's frame on the screen, which each frame in the parent's space is measured from.</param>
    /// <param name="depth">How deep they are.</param>
    /// <returns>An autoreleased <c>NSArray</c> of the elements, which the parent retains when it is set as its children.</returns>
    private static ObjectiveCObject Elements(Publishing publishing, int[] ids, ObjectiveCObject parent, in CoreGraphicsRect parentFrame, int depth)
    {
        List<nint> elements = [with(ids.Length)];
        foreach (var id in ids)
        {
            if (publishing.Tree.Get(id) is not { } node)
            {
                continue;
            }

            var frame = publishing.Frame.ToCocoa(node.Bounds);
            var element = Element(publishing, node, parent, frame);
            if (element.IsNone)
            {
                continue;
            }

            // The frame in the parent's space keeps the element in place when its parent moves, which a frame on the screen does not.
            NativeMethods.SendVoidRect(element.ToPointer(), CocoaSelectors.SetAccessibilityFrameInParentSpace.ToPointer(), MacElementActions.InParent(frame, parentFrame));
            Describe(publishing.Holds, element, node);
            if (id == publishing.Tree.FocusedId)
            {
                publishing.Focused = element;
            }

            if (node.Children.Length > 0 && depth < MostDepth)
            {
                ObjectiveCMessages.SendVoid(element, CocoaSelectors.SetAccessibilityChildren, Elements(publishing, node.Children, element, frame, depth + 1));
            }

            elements.Add(element.ToPointer());
        }

        return CocoaArrays.Of(CollectionsMarshal.AsSpan(elements));
    }

    /// <summary>Makes the autoreleased element of a node.</summary>
    /// <param name="publishing">What the publishing shares.</param>
    /// <param name="node">The node.</param>
    /// <param name="parent">The element or view it is under.</param>
    /// <param name="frame">The node's frame on the screen, in points.</param>
    /// <returns>The element, or none when AppKit made none.</returns>
    private static ObjectiveCObject Element(Publishing publishing, AccessibleNode node, ObjectiveCObject parent, in CoreGraphicsRect frame)
    {
        // The element is made from its own class, which answers VoiceOver's actions, and described by the setters Apple documents for
        // NSAccessibilityElement. The element copies its role and label, so the strings made for the calls are given back after them.
        var element = ObjectiveCMessages.Send(
            ObjectiveCMessages.Send(ObjectiveCMessages.Send(MacElementTargets.ClassOf().Class.AsObject, CocoaSelectors.Alloc), CocoaSelectors.Init),
            CocoaSelectors.Autorelease);
        if (element.IsNone)
        {
            return element;
        }

        FoundationStrings.SendVoid(publishing.Holds, element, CocoaSelectors.SetAccessibilityRole, MacRoles.RoleOf(node.Role, node.States));
        FoundationStrings.SendVoid(publishing.Holds, element, CocoaSelectors.SetAccessibilityLabel, node.Name);
        NativeMethods.SendVoidRect(element.ToPointer(), CocoaSelectors.SetAccessibilityFrame.ToPointer(), frame);
        ObjectiveCMessages.SendVoid(element, CocoaSelectors.SetAccessibilityParent, parent);
        return element;
    }

    /// <summary>Gives an element its node's subrole, value, help and states.</summary>
    /// <param name="holds">Gives back the strings made for the calls.</param>
    /// <param name="element">The element.</param>
    /// <param name="node">The node.</param>
    private static void Describe(ObjectiveCRuntimeHolds holds, ObjectiveCObject element, AccessibleNode node)
    {
        if (MacRoles.SubroleOf(node.Role, node.LandmarkType) is { } subrole)
        {
            FoundationStrings.SendVoid(holds, element, CocoaSelectors.SetAccessibilitySubrole, subrole);
        }

        // The element's actions and text questions find their node by this.
        FoundationStrings.SendVoid(holds, element, CocoaSelectors.SetAccessibilityIdentifier, MacElementActions.IdentifierOf(node.Id));
        DescribeValue(holds, element, node);
        var states = node.States;
        if (HelpOf(node) is { Length: > 0 } help)
        {
            FoundationStrings.SendVoid(holds, element, CocoaSelectors.SetAccessibilityHelp, help);
        }

        ObjectiveCMessages.SendVoid(element, CocoaSelectors.SetAccessibilityEnabled, IsSet(states, AccessibleStates.Enabled));
        ObjectiveCMessages.SendVoid(element, CocoaSelectors.SetAccessibilityFocused, IsSet(states, AccessibleStates.Focused));
        ObjectiveCMessages.SendVoid(element, CocoaSelectors.SetAccessibilitySelected, IsSet(states, AccessibleStates.Selected));
        if (IsSet(states, AccessibleStates.Expandable))
        {
            ObjectiveCMessages.SendVoid(element, CocoaSelectors.SetAccessibilityExpanded, IsSet(states, AccessibleStates.Expanded));
        }
    }

    /// <summary>Gives an element its node's value: its text, its heading level, whether it is on, or its place in a range.</summary>
    /// <param name="holds">Gives back the strings made for the calls.</param>
    /// <param name="element">The element.</param>
    /// <param name="node">The node.</param>
    private static void DescribeValue(ObjectiveCRuntimeHolds holds, ObjectiveCObject element, AccessibleNode node)
    {
        if (node.Text is { } text)
        {
            FoundationStrings.SendVoid(holds, element, CocoaSelectors.SetAccessibilityValue, text.Value);
        }
        else if (node.HeadingLevel > 0)
        {
            // A heading's value is its level, as it is for the headings of a web page.
            ObjectiveCMessages.SendVoid(element, CocoaSelectors.SetAccessibilityValue, ObjectiveCMessages.Send(Numbers, CocoaSelectors.NumberWithInteger, (nuint)node.HeadingLevel));
        }
        else if (node.Role is AccessibleRole.CheckBox or AccessibleRole.RadioButton or AccessibleRole.ToggleButton)
        {
            // AppKit reads a check box's, radio button's or switch's value as a number: 1 when on.
            var number = ObjectiveCMessages.Send(Numbers, CocoaSelectors.NumberWithInteger, IsSet(node.States, AccessibleStates.Checked) ? On : Off);
            ObjectiveCMessages.SendVoid(element, CocoaSelectors.SetAccessibilityValue, number);
        }
        else if (node.Value is { IsRange: true } range)
        {
            // A slider or other adjustable element reads its value as a number in a range, which increment and decrement move.
            var numbers = Numbers;
            ObjectiveCMessages.SendVoid(element, CocoaSelectors.SetAccessibilityValue, NumberOf(numbers, range.Current));
            ObjectiveCMessages.SendVoid(element, CocoaSelectors.SetAccessibilityMinValue, NumberOf(numbers, range.Minimum));
            ObjectiveCMessages.SendVoid(element, CocoaSelectors.SetAccessibilityMaxValue, NumberOf(numbers, range.Maximum));
        }
    }

    /// <summary>Gets the help VoiceOver speaks: what the element is, then what it does, as AppKit has one text for both.</summary>
    /// <param name="node">The node.</param>
    /// <returns>The help, or empty.</returns>
    private static string HelpOf(AccessibleNode node)
    {
        if (node.Hint.Length == 0)
        {
            return node.Description;
        }

        return node.Description.Length == 0 ? node.Hint : $"{node.Description} {node.Hint}";
    }

    /// <summary>Makes an autoreleased <c>NSNumber</c> of a double.</summary>
    /// <param name="numbers">The <c>NSNumber</c> class.</param>
    /// <param name="value">The number.</param>
    /// <returns>The object.</returns>
    private static ObjectiveCObject NumberOf(ObjectiveCObject numbers, double value) =>
        new(NativeMethods.SendDoubleArgument(numbers.ToPointer(), CocoaSelectors.NumberWithDouble.ToPointer(), value));

    /// <summary>Tells whether a state is set.</summary>
    /// <param name="states">The states.</param>
    /// <param name="state">The state.</param>
    /// <returns><see langword="true"/> when it is set.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsSet(AccessibleStates states, AccessibleStates state) => (states & state) != 0;

    /// <summary>Publishes the document and everything under it again after the tree changed.</summary>
    private void Publish()
    {
        if (_tree is not { } tree || _view is null || FindDocument(tree) is not { } document)
        {
            return;
        }

        // The elements and arrays made here are autoreleased; the view keeps what it is given, and the pool frees the rest.
        using var pool = AutoreleasePoolScope.Push();
        var view = _view.Object;
        FoundationStrings.SendVoid(_holds, view, CocoaSelectors.SetAccessibilityLabel, document.Name);
        FoundationStrings.SendVoid(_holds, view, CocoaSelectors.SetAccessibilityHelp, document.Description);
        var publishing = new Publishing(tree, ScreenFrame.Of(view), _holds);
        ObjectiveCMessages.SendVoid(
            view,
            CocoaSelectors.SetAccessibilityChildren,
            Elements(publishing, document.Children, view, CocoaMessages.SendRect(view, CocoaSelectors.AccessibilityFrame), 0));
        NativeMethods.PostAccessibilityNotification(view.ToPointer(), CocoaFrameworks.AppKitConstant("NSAccessibilityLayoutChangedNotification").ToPointer());
        if (publishing.Focused.IsNone || tree.FocusedId == _focusPosted)
        {
            return;
        }

        // VoiceOver follows the keyboard only when told it moved, so it is told once per move, not once per frame.
        _focusPosted = tree.FocusedId;
        using var name = FoundationStrings.Create(_holds, FocusedElementChanged);
        NativeMethods.PostAccessibilityNotification(publishing.Focused.ToPointer(), ObjectiveCReference.ObjectOf(name).ToPointer());
    }

    /// <summary>Has VoiceOver speak a message.</summary>
    /// <param name="message">The words to speak.</param>
    private void Announce(string message)
    {
        if (_view is null)
        {
            return;
        }

        using var pool = AutoreleasePoolScope.Push();
        using var words = FoundationStrings.Create(_holds, message);
        var priority = ObjectiveCMessages.Send(Numbers, CocoaSelectors.NumberWithInteger, HighPriority);
        var values = CocoaArrays.Of([ObjectiveCReference.ObjectOf(words).ToPointer(), priority.ToPointer()]);
        var keys = CocoaArrays.Of(
            [CocoaFrameworks.AppKitConstant("NSAccessibilityAnnouncementKey").ToPointer(), CocoaFrameworks.AppKitConstant("NSAccessibilityPriorityKey").ToPointer()]);
        var info = ObjectiveCMessages.Send(CocoaFrameworks.Class("NSDictionary"u8).AsObject, CocoaSelectors.DictionaryWithObjectsForKeys, values, keys);
        NativeMethods.PostAccessibilityNotification(
            _view.Object.ToPointer(),
            CocoaFrameworks.AppKitConstant("NSAccessibilityAnnouncementRequestedNotification").ToPointer(),
            info.ToPointer());
    }

    /// <summary>What one publish of the tree shares while it makes the elements.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="frame">How the view's points map to the screen.</param>
    /// <param name="holds">Gives back the strings made for the calls.</param>
    private sealed class Publishing(IAccessibleTree tree, ScreenFrame frame, ObjectiveCRuntimeHolds holds)
    {
        /// <summary>Gets the tree.</summary>
        internal IAccessibleTree Tree { get; } = tree;

        /// <summary>Gets how the view's points map to the screen.</summary>
        internal ScreenFrame Frame { get; } = frame;

        /// <summary>Gets the object that gives back the strings made for the calls.</summary>
        internal ObjectiveCRuntimeHolds Holds { get; } = holds;

        /// <summary>Gets or sets the element of the node with the keyboard, or none.</summary>
        internal ObjectiveCObject Focused { get; set; }
    }

    /// <summary>Passes the tree's changes to the bridge.</summary>
    /// <param name="bridge">The bridge.</param>
    private sealed class ChangeObserver(MacAccessibilityBridge bridge) : IObserver<AccessibleChange>
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnNext(AccessibleChange value)
        {
            if (value is { Kind: AccessibleChangeKind.Announcement, Message: { } message })
            {
                bridge.Announce(message);
                return;
            }

            bridge.Publish();
        }

        /// <inheritdoc/>
        public void OnError(Exception error)
        {
            // A failed change stream leaves VoiceOver with what was last published.
        }

        /// <inheritdoc/>
        public void OnCompleted()
        {
            // A finished change stream leaves VoiceOver with what was last published.
        }
    }
}
