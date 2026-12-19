// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Elements;

/// <summary>Turns the hints an app gives an element, and the label and keys it has, into what screen readers are told.</summary>
internal static class ElementHints
{
    /// <summary>Gets the role an element's hints give it: a heading for text with a level, and a landmark for a panel that is one.</summary>
    /// <param name="element">The element.</param>
    /// <param name="own">The element's own role.</param>
    /// <returns>The role.</returns>
    internal static AccessibleRole RoleOf(IElement element, AccessibleRole own)
    {
        var hints = element.ElementState.Hints;
        return own switch
        {
            AccessibleRole.Label when hints.HeadingLevel > 0 => AccessibleRole.Heading,
            AccessibleRole.Panel or AccessibleRole.Group when hints.Landmark != AccessibleLandmark.None => AccessibleRole.Landmark,
            _ => own,
        };
    }

    /// <summary>Gets the kind of landmark an element is, in the words the platforms share.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The kind, or empty.</returns>
    internal static string LandmarkOf(IElement element) => element.ElementState.Hints.Landmark switch
    {
        AccessibleLandmark.Main => "main",
        AccessibleLandmark.Navigation => "navigation",
        AccessibleLandmark.Search => "search",
        AccessibleLandmark.Form => "form",
        AccessibleLandmark.Region => "region",
        _ => string.Empty,
    };

    /// <summary>Gets the description of an element: what is wrong with it first, then what the app says, then what the element says itself.</summary>
    /// <param name="element">The element.</param>
    /// <param name="own">The element's own description, such as its tool tip.</param>
    /// <returns>The description.</returns>
    internal static string DescriptionOf(IElement element, string own)
    {
        var given = element.ElementState.Hints.Description;
        if (element is TextField { Error.Length: > 0 } invalid)
        {
            return given.Length == 0 ? invalid.Error : $"{invalid.Error} {given}";
        }

        return given.Length == 0 ? own : given;
    }

    /// <summary>Gets whether an element is left out of what readers see. One that holds something the keyboard can reach never is.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when it is left out.</returns>
    internal static bool IsLeftOut(IElement element) => element.ElementState.Hints.IsDecorative && !HoldsFocusable(element);

    /// <summary>Gets the nearest element readers see at or above one, so a point on a decoration finds what it decorates.</summary>
    /// <param name="element">The element.</param>
    /// <returns>What readers see there.</returns>
    internal static IElement Seen(IElement element)
    {
        var seen = element;
        for (var at = element; at is not null; at = at.Parent)
        {
            if (IsLeftOut(at) && at.Parent is { } parent)
            {
                seen = parent;
            }
        }

        return seen;
    }

    /// <summary>Gets the label just before a control in its panel, as a form's label names its field.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The label, or <see langword="null"/> for an element that does not take the keyboard or has no label before it.</returns>
    internal static Label? LabelBefore(IElement element)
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
                return children[i - 1] is Label { Text.Length: > 0 } label ? label : null;
            }
        }

        return null;
    }

    /// <summary>Gets the control a label names: the next one in its panel, when the label is what names it.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The control, or <see langword="null"/>.</returns>
    internal static IElement? NamedBy(IElement element)
    {
        if (element is not Label label || label.Parent is not IPanel panel)
        {
            return null;
        }

        var children = panel.Children;
        for (var i = 1; i < children.Count; i++)
        {
            if (children[i - 1] == label)
            {
                return LabelBefore(children[i]) == label ? children[i] : null;
            }
        }

        return null;
    }

    /// <summary>Gets the keys that use a menu item.</summary>
    /// <param name="host">The window.</param>
    /// <param name="element">The element.</param>
    /// <returns>The keys; none for anything but a menu item.</returns>
    internal static AccessibleKeys KeysOf(ElementHost host, IElement element)
    {
        if (element is not MenuItem { IsSeparator: false } item)
        {
            return AccessibleKeys.None;
        }

        var mnemonic = MnemonicOf(item);
        var shortcut = ElementMenus.ShortcutOf(host, item);
        return mnemonic.Length == 0 && shortcut.Length == 0 ? AccessibleKeys.None : new(mnemonic, SequenceOf(host, item), shortcut);
    }

    /// <summary>Gets the keys pressed in turn to reach a menu item from the window's menu bar.</summary>
    /// <param name="host">The window.</param>
    /// <param name="item">The item.</param>
    /// <returns>The keys, or empty when a menu on the way has no access key or the item is in no menu bar.</returns>
    private static string SequenceOf(ElementHost host, MenuItem item)
    {
        var sequence = string.Empty;
        IElement? at = item;
        while (at is MenuItem step)
        {
            var isTitle = step.Parent is MenuBar;
            var key = isTitle ? TitleKeyOf(host, step) : MnemonicOf(step);
            if (key.Length == 0)
            {
                return string.Empty;
            }

            sequence = sequence.Length == 0 ? key : $"{key}:{sequence}";
            if (isTitle)
            {
                return sequence;
            }

            at = step.Parent;
        }

        return string.Empty;
    }

    /// <summary>Gets the keys that open a menu of the menu bar, such as "Alt+F".</summary>
    /// <param name="host">The window.</param>
    /// <param name="title">The menu's title.</param>
    /// <returns>The keys, or empty.</returns>
    private static string TitleKeyOf(ElementHost host, MenuItem title) =>
        title.Access.Index < 0 ? string.Empty : Conventions.ShortcutLabels.Label(host.Conventions, title.Access.Key, KeyModifiers.Alt);

    /// <summary>Gets the access key of a menu item as the screen shows it.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The key, or empty.</returns>
    private static string MnemonicOf(MenuItem item) =>
        item.Access.Index < 0 ? string.Empty : char.ToUpperInvariant(item.Access.Shown[item.Access.Index]).ToString();

    /// <summary>Gets whether the keyboard can reach an element or something in it.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when it can.</returns>
    private static bool HoldsFocusable(IElement element)
    {
        if (ElementInput.IsFocusable(element))
        {
            return true;
        }

        if (element is not IPanel panel)
        {
            return false;
        }

        foreach (var child in panel.Children)
        {
            if (HoldsFocusable(child))
            {
                return true;
            }
        }

        return false;
    }
}
