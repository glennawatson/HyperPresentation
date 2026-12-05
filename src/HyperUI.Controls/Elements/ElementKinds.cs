// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperUI.Controls.Painting;
using HyperUI.Core.Accessibility;
using HyperUI.Core.Input;
using HyperUI.Windowing.Rendering;

namespace HyperUI.Controls.Elements;

/// <summary>
/// The behaviour of the elements beyond the first set: how each is measured, drawn, pressed, keyed and published. The core
/// layout, painter, input and accessibility helpers ask here for any kind they do not know, so each kind's behaviour stays in
/// one place.
/// </summary>
internal static class ElementKinds
{
    /// <summary>Measures an element of a kind kept here.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <returns>The size, or <see langword="null"/> for a kind not kept here.</returns>
    internal static ControlSize? Measure(ControlLook look, Element element) => element switch
    {
        Spacer => default(ControlSize),
        Switch toggle => SwitchPainter.Measure(look, toggle.Text),
        Link link => LinkPainter.Measure(look, link.Text),
        InfoBar info => InfoBarPainter.Measure(look, info.Title, info.Message, info.IsClosable),
        BusyIndicator => BusyPainter.Measure(look),
        _ => null,
    };

    /// <summary>Gets whether an element of a kind kept here stretches across a column.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    internal static bool Stretches(Element element) => element is InfoBar;

    /// <summary>Gets whether an element of a kind kept here takes the keyboard.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    internal static bool TakesKeyboard(Element element) => element is Switch or Link;

    /// <summary>Draws an element of a kind kept here.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="element">The element.</param>
    /// <param name="state">Its state.</param>
    internal static void Draw(IFramePass pass, ElementHost host, Element element, ControlState state)
    {
        var look = host.Look;
        var bounds = element.Bounds;
        switch (element)
        {
            case Switch toggle:
            {
                SwitchPainter.Draw(pass, look, bounds, toggle.Text, toggle.IsOn, state);
                break;
            }

            case Link link:
            {
                LinkPainter.Draw(pass, look, bounds, link.Text, state);
                break;
            }

            case InfoBar info:
            {
                InfoBarPainter.Draw(pass, look, bounds, (int)info.Kind, info.Title, info.Message, info.IsClosable);
                break;
            }

            case BusyIndicator { IsActive: true }:
            {
                BusyPainter.Draw(pass, look, bounds, host.Clock);
                host.IsAnimating |= !look.ReduceMotion;
                break;
            }

            default:
            {
                // A spacer, an idle indicator and kinds this layer does not know draw nothing.
                break;
            }
        }
    }

    /// <summary>Does what a click on an element of a kind kept here does.</summary>
    /// <param name="host">The host.</param>
    /// <param name="element">The element.</param>
    /// <param name="x">Where the click came up, across.</param>
    /// <param name="y">Where the click came up, down.</param>
    internal static void Click(ElementHost host, Element element, double x, double y)
    {
        switch (element)
        {
            case Switch toggle:
            {
                toggle.Toggle();
                break;
            }

            case Link link:
            {
                link.Click();
                break;
            }

            case InfoBar info when InfoBarPainter.CloseBounds(host.Look, info.Bounds).Contains(x, y):
            {
                info.Close();
                break;
            }

            default:
            {
                // Other kinds act on the press, or not at all.
                break;
            }
        }
    }

    /// <summary>Lets an element of a kind kept here use a key.</summary>
    /// <param name="host">The host.</param>
    /// <param name="element">The element.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    internal static bool Key(ElementHost host, Element element, Key key, KeyModifiers held) => element switch
    {
        Switch toggle when key == Core.Input.Key.Space => Do(toggle.Toggle),
        Link link when key is Core.Input.Key.Space or Core.Input.Key.Enter => Do(link.Click),
        _ => false,
    };

    /// <summary>Gets the role of an element of a kind kept here.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The role, or <see langword="null"/>.</returns>
    internal static AccessibleRole? Role(Element element) => element switch
    {
        Switch => AccessibleRole.ToggleButton,
        Link => AccessibleRole.Link,
        InfoBar => AccessibleRole.StatusBar,
        BusyIndicator => AccessibleRole.ProgressBar,
        Spacer => AccessibleRole.Panel,
        _ => null,
    };

    /// <summary>Gets the name a reader speaks for an element of a kind kept here.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The name, or <see langword="null"/>.</returns>
    internal static string? NameOf(Element element) => element switch
    {
        Switch toggle => toggle.Text,
        Link link => link.Text,
        InfoBar info => string.IsNullOrEmpty(info.Title) ? info.Message : $"{info.Title}: {info.Message}",
        BusyIndicator busy => busy.Text,
        _ => null,
    };

    /// <summary>Gets the states of an element of a kind kept here.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The states.</returns>
    internal static AccessibleStates States(Element element) => element switch
    {
        Switch { IsOn: true } => AccessibleStates.Checked | AccessibleStates.Pressed,
        BusyIndicator { IsActive: true } => AccessibleStates.Busy,
        _ => AccessibleStates.None,
    };

    /// <summary>Gets the actions of an element of a kind kept here.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The actions, or <see langword="null"/>.</returns>
    internal static string[]? Actions(Element element) => element switch
    {
        Switch => [AccessibleActions.Toggle],
        Link => [AccessibleActions.Click],
        _ => null,
    };

    /// <summary>Does a reader's action on an element of a kind kept here.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when the element has an action.</returns>
    internal static bool Act(Element element) => element switch
    {
        Switch toggle => Do(toggle.Toggle),
        Link link => Do(link.Click),
        _ => false,
    };

    /// <summary>Runs an action.</summary>
    /// <param name="action">The action.</param>
    /// <returns><see langword="true"/>.</returns>
    private static bool Do(Action action)
    {
        action();
        return true;
    }
}
