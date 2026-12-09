// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>An element that lays out others one after another, as a KDE box layout does.</summary>
[DebuggerDisplay("{GetType().Name,nq} {Name}: {Children.Count} children")]
public class Panel : Element
{
    /// <summary>The children, in order.</summary>
    private readonly List<Element> _children = [];

    /// <summary>Initializes a new instance of the <see cref="Panel"/> class.</summary>
    /// <param name="orientation">The direction.</param>
    public Panel(Orientation orientation) => Orientation = orientation;

    /// <summary>Gets the direction the children are laid out in.</summary>
    public Orientation Orientation { get; }

    /// <summary>Gets the children, in order.</summary>
    public IReadOnlyList<Element> Children => _children;

    /// <summary>Gets or sets the space between children in device pixels, or NaN for the look's spacing.</summary>
    public double Spacing
    {
        get;
        set => SetLayout(ref field, value);
    } = double.NaN;

    /// <summary>Gets or sets the space inside the panel's edge in device pixels, or NaN for the panel's own default.</summary>
    public double Padding
    {
        get;
        set => SetLayout(ref field, value);
    } = double.NaN;

    /// <summary>Adds a child at the end.</summary>
    /// <param name="child">The child, which must not be in another panel or tree.</param>
    /// <exception cref="InvalidOperationException">The child is already in a panel or a tree.</exception>
    public void Add(Element child)
    {
        ArgumentNullException.ThrowIfNull(child);
        if (child.Parent is not null || child.Host is not null)
        {
            throw new InvalidOperationException("The element is already in a tree.");
        }

        child.Parent = this;
        _children.Add(child);
        Owner()?.Reader?.AttachBranch(child, true);
        Invalidate(true);
    }

    /// <summary>Takes a child out.</summary>
    /// <param name="child">The child.</param>
    /// <returns><see langword="true"/> when it was a child of this panel.</returns>
    public bool Remove(Element child)
    {
        if (child is null || !_children.Remove(child))
        {
            return false;
        }

        child.Parent = null;
        Owner()?.ForgetBranch(child);
        Invalidate(true);
        return true;
    }

    /// <summary>Checks whether the panel owns a particular child, not just its popup placement.</summary>
    /// <param name="child">The element.</param>
    /// <returns>Whether it is in the child list.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal bool ContainsChild(Element child) => _children.Contains(child);

    /// <summary>Moves a child to a new place among the others, keeping the others' order.</summary>
    /// <param name="child">The child.</param>
    /// <param name="index">Its new place.</param>
    internal void MoveChild(Element child, int index)
    {
        if (!_children.Remove(child))
        {
            return;
        }

        _children.Insert(Math.Clamp(index, 0, _children.Count), child);
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        // Element has no finalizer and its Dispose passes true, so this always runs from Dispose and may release the children.
        for (var i = 0; i < _children.Count; i++)
        {
            _children[i].Dispose();
        }
    }
}
