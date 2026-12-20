// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using HyperPresentation.Shared;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Pages chosen from a list down the side, as a settings window or an app's main sections are: the list names each page by its
/// <see cref="TabPage.Header"/>, and the page chosen fills the room beside it. The list takes the keyboard and is read to screen readers
/// as a list; the pages not chosen are neither drawn nor reached.
/// </summary>
[DebuggerDisplay("NavigationView {Name}: page {SelectedIndex}")]
public sealed partial class NavigationView : IGenerated, IHorizontal
{
    /// <summary>Signals each page the user chooses.</summary>
    private readonly Signal<int> _selectionChanged = new();

    /// <summary>Follows the pages the user chooses in the list.</summary>
    private readonly IDisposable _paneChoices;

    /// <summary>The headers the list was last given, so it is given new ones only when a page's header changes.</summary>
    private string[] _headers = [];

    /// <summary>Initializes a new instance of the <see cref="NavigationView"/> class.</summary>
    public NavigationView()
    {
        Pane = new();
        Add(Pane);
        _paneChoices = Pane.SelectedIndexChanged.SubscribeSafe(Choose);
    }

    /// <summary>
    /// Gets or sets the page shown, from 0 and kept within the pages; one set before the pages are added is kept within them once they
    /// are laid out. Setting it from code signals nothing.
    /// </summary>
    [Range(-1, int.MaxValue)]
    public int SelectedIndex
    {
        get;
        set
        {
            var pages = PageCount;
            if (!SetPaint(ref field, pages > 0 ? Math.Clamp(value, 0, pages - 1) : Math.Max(0, value)))
            {
                return;
            }

            Pane.SelectedIndex = field;
        }
    }

    /// <summary>Gets or sets a value indicating whether the list of pages shows; off gives the page the whole room.</summary>
    public bool IsPaneOpen
    {
        get => Pane.IsVisible;
        set => ElementChanges.Value(this, Pane.IsVisible, value, static (e, v) => e.Pane.IsVisible = v);
    }

    /// <summary>Gets the pages the user chooses.</summary>
    public IObservable<int> SelectedIndexChanged => _selectionChanged;

    /// <summary>Gets the page shown, or <see langword="null"/> when there is none at <see cref="SelectedIndex"/>.</summary>
    public IElement? SelectedPage => PageAt(SelectedIndex);

    /// <summary>Gets the number of pages.</summary>
    public int PageCount => Math.Max(0, Children.Count - 1);

    /// <summary>Gets the list of pages down the side, the first child.</summary>
    public ListView Pane { get; }

    /// <summary>Gets a page.</summary>
    /// <param name="index">The page, from 0.</param>
    /// <returns>The page, or <see langword="null"/> outside them.</returns>
    public IElement? PageAt(int index) => index >= 0 && index < PageCount ? Children[index + 1] : null;

    /// <summary>Gets whether a child shows: the list while it is open, and the page chosen.</summary>
    /// <param name="child">The child.</param>
    /// <returns><see langword="true"/> when it shows.</returns>
    public bool Shows(IElement child) => child == Pane || child == SelectedPage;

    /// <summary>Gives the list the pages' headers when one has changed, and the page chosen, kept within the pages there are.</summary>
    public void SyncPane()
    {
        var count = PageCount;
        if (count > 0 && SelectedIndex >= count)
        {
            SelectedIndex = count - 1;
        }

        var same = _headers.Length == count;
        for (var i = 0; same && i < count; i++)
        {
            same = string.Equals(_headers[i], TabStrip.HeaderOf(Children[i + 1]), StringComparison.Ordinal);
        }

        if (!same)
        {
            _headers = new string[count];
            for (var i = 0; i < count; i++)
            {
                _headers[i] = TabStrip.HeaderOf(Children[i + 1]);
            }

            Pane.Items = _headers;
        }

        Pane.SelectedIndex = SelectedIndex;
    }

    /// <summary>Shows the page the user chose in the list, and signals it; the list signals only a row it has that is not the one chosen.</summary>
    /// <param name="index">The page.</param>
    private void Choose(int index)
    {
        SelectedIndex = index;
        _selectionChanged.OnNext(index);
    }

    /// <summary>Stops following the list and completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        _paneChoices.Dispose();
        _selectionChanged.CompleteAndDispose();
    }
}
