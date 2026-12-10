// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Windowing.Accessibility;

namespace HyperPresentation.Platform.MacOS;

/// <summary>
/// Publishes the app to VoiceOver and other macOS assistive technology. The window's content view becomes the document, with
/// the page text as its value, and each block of the page becomes an accessibility element under it, so VoiceOver can read the page
/// and move by heading, list item, table cell and figure. Everything but <see cref="IsAssistiveTechnologyActive"/> runs on the
/// window thread.
/// </summary>
[DebuggerDisplay("MacAccessibilityBridge: VoiceOver {IsAssistiveTechnologyActive}")]
public sealed class MacAccessibilityBridge : IAccessibilityBridge
{
    /// <summary>The deepest a tree is published, which no real window comes near.</summary>
    private const int MostDepth = 64;

    /// <summary>The tree being served.</summary>
    private IAccessibleTree? _tree;

    /// <summary>The subscription to the tree's changes.</summary>
    private IDisposable? _changes;

    /// <summary>The window's content view, which stands for the document.</summary>
    private ulong _view;

    /// <summary>Whether the tree has been asked to build itself, which it does only for a reader.</summary>
    private bool _reading;

    /// <summary>The node VoiceOver was last told the keyboard moved to.</summary>
    private int _focusPosted = -1;

    /// <inheritdoc/>
    public bool IsAssistiveTechnologyActive =>
        NativeMethods.SendFlag(NativeMethods.Send(NativeMethods.GetClass("NSWorkspace"), Selectors.SharedWorkspace), Selectors.IsVoiceOverEnabled) != 0;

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
        _view = 0;
    }

    /// <summary>Tells the bridge which view stands for the document. Called once, right after the window is created.</summary>
    /// <param name="view">The window's content view.</param>
    internal void AttachView(nint view)
    {
        _view = (ulong)view;
        NativeMethods.SendVoidFlag(view, Selectors.SetAccessibilityElement, 1);
        NativeMethods.SendVoid(view, Selectors.SetAccessibilityRole, Cocoa.Cocoa.Text("AXTextArea"));
    }

    /// <summary>Asks the tree to build itself once VoiceOver is on. The tree builds nothing until a reader asks, and VoiceOver reads what is published here instead of asking the tree.</summary>
    internal void FollowVoiceOver()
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
    internal void FollowVoiceOver(bool readerOn)
    {
        if (_reading || _tree is not { } tree || !readerOn)
        {
            return;
        }

        _reading = true;
        _ = tree.Get(tree.RootId);
    }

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
    /// <param name="depth">How deep they are.</param>
    /// <returns>An array of the elements.</returns>
    private static nint Elements(Publishing publishing, int[] ids, nint parent, int depth)
    {
        var array = NativeMethods.Send(NativeMethods.GetClass("NSMutableArray"), Selectors.Array);
        foreach (var id in ids)
        {
            if (publishing.Tree.Get(id) is not { } node)
            {
                continue;
            }

            var role = Cocoa.Cocoa.Text(MacRoles.RoleOf(node.Role, node.States));
            var element = NativeMethods.SendElement(publishing.Maker, Selectors.AccessibilityElement, role, publishing.Frame.ToCocoa(node.Bounds), Cocoa.Cocoa.Text(node.Name), parent);
            Describe(element, node);
            if (id == publishing.Tree.FocusedId)
            {
                publishing.Focused = element;
            }

            if (node.Children.Length > 0 && depth < MostDepth)
            {
                NativeMethods.SendVoid(element, Selectors.SetAccessibilityChildren, Elements(publishing, node.Children, element, depth + 1));
            }

            NativeMethods.SendVoid(array, Selectors.AddObject, element);
        }

        return array;
    }

    /// <summary>Gives an element its node's subrole, value, help and states.</summary>
    /// <param name="element">The element.</param>
    /// <param name="node">The node.</param>
    private static void Describe(nint element, AccessibleNode node)
    {
        if (MacRoles.SubroleOf(node.Role) is { } subrole)
        {
            NativeMethods.SendVoid(element, Selectors.SetAccessibilitySubrole, Cocoa.Cocoa.Text(subrole));
        }

        var states = node.States;
        if (node.Text is { } text)
        {
            NativeMethods.SendVoid(element, Selectors.SetAccessibilityValue, Cocoa.Cocoa.Text(text.Value));
        }
        else if (node.Role is AccessibleRole.CheckBox or AccessibleRole.RadioButton or AccessibleRole.ToggleButton)
        {
            // AppKit reads a check box's, radio button's or switch's value as a number: 1 when on.
            var on = NativeMethods.Send(NativeMethods.GetClass("NSNumber"), Selectors.NumberWithInteger, Flag(states, AccessibleStates.Checked));
            NativeMethods.SendVoid(element, Selectors.SetAccessibilityValue, on);
        }

        if (node.Description.Length > 0)
        {
            NativeMethods.SendVoid(element, Selectors.SetAccessibilityHelp, Cocoa.Cocoa.Text(node.Description));
        }

        DescribeStates(element, states);
    }

    /// <summary>Gives an element its node's enabled, focused, selected and expanded states.</summary>
    /// <param name="element">The element.</param>
    /// <param name="states">The node's states.</param>
    private static void DescribeStates(nint element, AccessibleStates states)
    {
        NativeMethods.SendVoidFlag(element, Selectors.SetAccessibilityEnabled, Flag(states, AccessibleStates.Enabled));
        NativeMethods.SendVoidFlag(element, Selectors.SetAccessibilityFocused, Flag(states, AccessibleStates.Focused));
        NativeMethods.SendVoidFlag(element, Selectors.SetAccessibilitySelected, Flag(states, AccessibleStates.Selected));
        if ((states & AccessibleStates.Expandable) != 0)
        {
            NativeMethods.SendVoidFlag(element, Selectors.SetAccessibilityExpanded, Flag(states, AccessibleStates.Expanded));
        }
    }

    /// <summary>Gets a state as an Objective-C BOOL.</summary>
    /// <param name="states">The states.</param>
    /// <param name="state">The state.</param>
    /// <returns>1 when it is set, else 0.</returns>
    private static byte Flag(AccessibleStates states, AccessibleStates state) => (byte)((states & state) != 0 ? 1 : 0);

    /// <summary>Publishes the document and everything under it again after the tree changed.</summary>
    private void Publish()
    {
        if (_tree is not { } tree || _view == 0 || FindDocument(tree) is not { } document)
        {
            return;
        }

        var view = (nint)_view;
        var pool = NativeMethods.AutoreleasePoolPush();
        try
        {
            NativeMethods.SendVoid(view, Selectors.SetAccessibilityLabel, Cocoa.Cocoa.Text(document.Name));
            NativeMethods.SendVoid(view, Selectors.SetAccessibilityHelp, Cocoa.Cocoa.Text(document.Description));
            NativeMethods.SendVoid(view, Selectors.SetAccessibilityValue, Cocoa.Cocoa.Text(document.Text?.Value ?? string.Empty));
            var publishing = new Publishing(tree, ScreenFrame.Of(view), NativeMethods.GetClass("NSAccessibilityElement"));
            NativeMethods.SendVoid(view, Selectors.SetAccessibilityChildren, Elements(publishing, document.Children, view, 0));
            NativeMethods.AccessibilityPostNotification(view, Cocoa.Cocoa.Text("AXLayoutChanged"));
            if (publishing.Focused != 0 && tree.FocusedId != _focusPosted)
            {
                // VoiceOver follows the keyboard only when told it moved, so it is told once per move, not once per frame.
                _focusPosted = tree.FocusedId;
                NativeMethods.AccessibilityPostNotification(publishing.Focused, Cocoa.Cocoa.Text("AXFocusedUIElementChanged"));
            }
        }
        finally
        {
            NativeMethods.AutoreleasePoolPop(pool);
        }
    }

    /// <summary>Has VoiceOver speak a message.</summary>
    /// <param name="message">The words to speak.</param>
    private void Announce(string message)
    {
        if (_view == 0)
        {
            return;
        }

        var pool = NativeMethods.AutoreleasePoolPush();
        try
        {
            var info = NativeMethods.SendPair(NativeMethods.GetClass("NSDictionary"), Selectors.DictionaryWithObject, Cocoa.Cocoa.Text(message), Cocoa.Cocoa.Text("AXAnnouncementKey"));
            NativeMethods.AccessibilityPostNotificationWithUserInfo((nint)_view, Cocoa.Cocoa.Text("AXAnnouncementRequested"), info);
        }
        finally
        {
            NativeMethods.AutoreleasePoolPop(pool);
        }
    }

    /// <summary>What one publish of the tree shares while it makes the elements.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="frame">How the view's points map to the screen.</param>
    /// <param name="maker">The NSAccessibilityElement class.</param>
    private sealed class Publishing(IAccessibleTree tree, ScreenFrame frame, nint maker)
    {
        /// <summary>Gets the tree.</summary>
        internal IAccessibleTree Tree { get; } = tree;

        /// <summary>Gets how the view's points map to the screen.</summary>
        internal ScreenFrame Frame { get; } = frame;

        /// <summary>Gets the NSAccessibilityElement class.</summary>
        internal nint Maker { get; } = maker;

        /// <summary>Gets or sets the element of the node with the keyboard, or 0.</summary>
        internal nint Focused { get; set; }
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
