// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests;

/// <summary>Lays out element hosts without a window, sends them input, paints them, and reads their published tree.</summary>
internal static class HostInput
{
    /// <summary>Makes a host over an element and lays it out at a size.</summary>
    /// <param name="frame">The frame whose shapes the look draws with.</param>
    /// <param name="content">The element.</param>
    /// <param name="width">The host's width.</param>
    /// <param name="height">The host's height.</param>
    /// <returns>The host.</returns>
    internal static ElementHost Laid(CpuFrame frame, IElement content, double width, double height)
    {
        var host = ElementHost.Attach(content, TestLook.For(frame.Shapes));
        host.Resize(new(0, 0, width, height));
        _ = ElementLayout.Update(host);
        return host;
    }

    /// <summary>Makes a host over one element in a column and lays it out at a size.</summary>
    /// <param name="frame">The frame whose shapes the look draws with.</param>
    /// <param name="element">The element.</param>
    /// <param name="width">The host's width.</param>
    /// <param name="height">The host's height.</param>
    /// <returns>The host.</returns>
    internal static ElementHost InColumn(CpuFrame frame, IElement element, double width, double height)
    {
        var column = new Column();
        column.Add(element);
        return Laid(frame, column, width, height);
    }

    /// <summary>Paints a host into a frame.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="host">The host.</param>
    internal static void Paint(CpuFrame frame, ElementHost host)
    {
        using var pass = frame.Backend.BeginFrame();
        ElementPainter.Paint(pass, host);
    }

    /// <summary>Clicks the middle of a box.</summary>
    /// <param name="host">The host.</param>
    /// <param name="bounds">The box.</param>
    internal static void Click(ElementHost host, in LayoutRect bounds) =>
        Click(host, (int)(bounds.X + (bounds.Width / (1 + 1))), (int)(bounds.Y + (bounds.Height / (1 + 1))));

    /// <summary>Clicks a point with the left button.</summary>
    /// <param name="host">The host.</param>
    /// <param name="x">The x position.</param>
    /// <param name="y">The y position.</param>
    internal static void Click(ElementHost host, double x, double y)
    {
        _ = ElementInput.Handle(host, new(WindowEventKind.PointerDown, (int)x, (int)y, (uint)PointerButtons.Left, 0));
        _ = ElementInput.Handle(host, new(WindowEventKind.PointerUp, (int)x, (int)y, (uint)PointerButtons.Left, 0));
    }

    /// <summary>Presses a key with no modifiers held.</summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <returns>Whether the host used the key.</returns>
    internal static bool Press(ElementHost host, Key key) => Press(host, key, KeyModifiers.None);

    /// <summary>Presses a key with modifiers held.</summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns>Whether the host used the key.</returns>
    internal static bool Press(ElementHost host, Key key, KeyModifiers held) =>
        ElementInput.Handle(host, new(WindowEventKind.KeyDown, 0, 0, (uint)key, (uint)held));

    /// <summary>Types text one character at a time.</summary>
    /// <param name="host">The host.</param>
    /// <param name="text">The text.</param>
    internal static void Type(ElementHost host, string text)
    {
        foreach (var character in text)
        {
            _ = ElementInput.Handle(host, new(WindowEventKind.TextInput, 0, 0, character, 0));
        }
    }

    /// <summary>Finds the first node of a role at or under a node, as readers walk the tree.</summary>
    /// <param name="readers">The published tree.</param>
    /// <param name="id">Where to start.</param>
    /// <param name="role">The role.</param>
    /// <returns>The node, or <see langword="null"/>.</returns>
    internal static AccessibleNode? Find(ElementAccessibility readers, int id, AccessibleRole role)
    {
        if (readers.Get(id) is not { } node)
        {
            return null;
        }

        if (node.Role == role)
        {
            return node;
        }

        foreach (var child in node.Children)
        {
            if (Find(readers, child, role) is { } found)
            {
                return found;
            }
        }

        return null;
    }
}
