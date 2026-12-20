// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Shared;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A menu of items and separators shown where it is asked for, such as under the pointer for a right click, with
/// <see cref="ElementHost.ShowMenu"/>, or as an element's <see cref="IElement.ContextMenu"/>.
/// </summary>
[DebuggerDisplay("Menu {Name}: {Children.Count} items")]
public sealed partial class Menu : IGenerated, IPanel
{
    /// <summary>Signals each time the menu opens as a context menu.</summary>
    private readonly Signal<IElement> _opened = new();

    /// <summary>
    /// Gets the element each time the menu opens as a context menu on it: the element under the pointer or with the keyboard,
    /// which may be a child of the element the menu is set on. The signal comes before the menu shows, so items can be changed.
    /// </summary>
    public IObservable<IElement> Opened => _opened;

    /// <summary>Signals that the menu is opening on an element.</summary>
    /// <param name="target">The element.</param>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public void SignalOpened(IElement target) => _opened.OnNext(target);

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Release() => _opened.CompleteAndDispose();
}
