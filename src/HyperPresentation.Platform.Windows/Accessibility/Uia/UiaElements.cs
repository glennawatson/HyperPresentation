// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Core.Accessibility;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace HyperPresentation.Platform.Windows.Accessibility.Uia;

/// <summary>
/// Holds the provider of each element so UI Automation gets the same object for the same element, and finds the root of a window.
/// UI Automation calls from its own threads, so every method is safe to call from any thread.
/// </summary>
[DebuggerDisplay("UiaElements: {_elements.Count} providers")]
[SupportedOSPlatform("windows")]
public sealed class UiaElements
{
    /// <summary>The most parents followed when looking for a window, which keeps a cycle from looping.</summary>
    private const int MaxDepth = 256;

    /// <summary>The providers by element number.</summary>
    private readonly Dictionary<int, UiaElement> _elements = [];

    /// <summary>Guards the providers.</summary>
    private readonly Lock _gate = new();

    /// <summary>Initializes a new instance of the <see cref="UiaElements"/> class that reports nothing.</summary>
    /// <param name="tree">The elements to serve.</param>
    public UiaElements(IAccessibleTree tree)
        : this(tree, NullLogger.Instance)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="UiaElements"/> class.</summary>
    /// <param name="tree">The elements to serve.</param>
    /// <param name="logger">The logger problems are reported to.</param>
    public UiaElements(IAccessibleTree tree, ILogger logger)
    {
        Tree = tree;
        Logger = logger;
    }

    /// <summary>Gets the elements being served.</summary>
    public IAccessibleTree Tree { get; }

    /// <summary>Gets the logger problems are reported to.</summary>
    public ILogger Logger { get; }

    /// <summary>Drops the provider of an element that has gone.</summary>
    /// <param name="id">The element's number.</param>
    public void Forget(int id)
    {
        lock (_gate)
        {
            _ = _elements.Remove(id);
        }
    }

    /// <summary>Gets the provider of an element, making it the first time.</summary>
    /// <param name="id">The element's number.</param>
    /// <returns>The provider.</returns>
    /// <remarks>Internal: it returns the internal COM provider type.</remarks>
    internal UiaElement Get(int id)
    {
        lock (_gate)
        {
            ref var element = ref CollectionsMarshal.GetValueRefOrAddDefault(_elements, id, out _);
            return element ??= new(this, id);
        }
    }

    /// <summary>Finds the provider of the element that stands for a window.</summary>
    /// <param name="window">The window's number.</param>
    /// <returns>The provider, or <see langword="null"/> when the tree has no such window.</returns>
    /// <remarks>Internal: it returns the internal COM provider type.</remarks>
    internal UiaElement? RootOfWindow(long window)
    {
        if (Tree.Get(Tree.RootId) is not { } application)
        {
            return null;
        }

        foreach (var id in application.Children)
        {
            if (Tree.Get(id) is { } candidate && candidate.WindowNumber == window)
            {
                return Get(id);
            }
        }

        return null;
    }

    /// <summary>Finds the provider of the window an element is in.</summary>
    /// <param name="node">The element.</param>
    /// <returns>The window's provider, or <see langword="null"/> when the element is not in a window.</returns>
    /// <remarks>Internal: it returns the internal COM provider type.</remarks>
    internal UiaElement? RootOf(AccessibleNode node)
    {
        var current = node;
        for (var depth = 0; depth < MaxDepth; depth++)
        {
            if (current.ParentId == Tree.RootId)
            {
                return Get(current.Id);
            }

            if (current.ParentId < 0 || Tree.Get(current.ParentId) is not { } parent)
            {
                return null;
            }

            current = parent;
        }

        return null;
    }
}
