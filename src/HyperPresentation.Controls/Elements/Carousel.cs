// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Shared;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Shows one of its children at a time, as a flip view or a slide show does, with a strip under it: arrows to the previous and next
/// child and a dot for each, or the position as numbers when there are more than twenty. Left and Right move through the children;
/// it never moves on its own.
/// </summary>
[DebuggerDisplay("Carousel {Name}: {SelectedIndex} of {Children.Count}")]
public sealed partial class Carousel : IKeyboardElement, IGenerated, IHorizontal
{
    /// <summary>The numbers the position shows: the place the child is and the number of children.</summary>
    private const int PositionNumbers = 2;

    /// <summary>Signals each child the user moves to.</summary>
    private readonly Signal<int> _selectionChanged = new();

    /// <summary>Gets or sets the child shown, from 0 and kept within the children there are. Setting it from code signals nothing.</summary>
    [Range(-1, int.MaxValue)]
    public int SelectedIndex
    {
        get;
        set => SetPaint(ref field, Children.Count > 0 ? Math.Clamp(value, 0, Children.Count - 1) : Math.Max(0, value));
    }

    /// <summary>Gets or sets a value indicating whether moving on from the last child goes to the first, and back from the first to the last.</summary>
    public bool IsLooping
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets the children the user moves to.</summary>
    public IObservable<int> SelectedIndexChanged => _selectionChanged;

    /// <summary>Gets the child shown, or <see langword="null"/> when there is none at <see cref="SelectedIndex"/>.</summary>
    public IElement? SelectedItem => SelectedIndex < Children.Count ? Children[SelectedIndex] : null;

    /// <summary>Gets the part of the strip under the pointer.</summary>
    public int HoverPart { get; internal set; } = Painting.CarouselPainter.None;

    /// <summary>Gets the text of the position, kept so frames make no strings.</summary>
    public Painting.NumberTexts PositionTexts { get; } = new(PositionNumbers);

    /// <summary>Moves to a child as the user would, looping when <see cref="IsLooping"/> is on, and signals when it moved.</summary>
    /// <param name="index">The child.</param>
    public void GoTo(int index)
    {
        var count = Children.Count;
        if (!IsEnabled || count == 0)
        {
            return;
        }

        var to = IsLooping ? ((index % count) + count) % count : Math.Clamp(index, 0, count - 1);
        if (to == SelectedIndex)
        {
            return;
        }

        SelectedIndex = to;
        _selectionChanged.OnNext(to);
    }

    /// <summary>Moves to the next child as the user would.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Next() => GoTo(SelectedIndex + 1);

    /// <summary>Moves to the previous child as the user would.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Previous() => GoTo(SelectedIndex - 1);

    /// <summary>Gets whether a child shows: only the one chosen.</summary>
    /// <param name="child">The child.</param>
    /// <returns><see langword="true"/> when it shows.</returns>
    public bool Shows(IElement child) => child == SelectedItem;

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Release() => _selectionChanged.CompleteAndDispose();
}
