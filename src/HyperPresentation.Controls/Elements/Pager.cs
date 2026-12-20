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
/// Moves through numbered pages of results: a previous arrow, the first and last page, the pages around the current one with
/// gaps marked between, and a next arrow.
/// </summary>
[DebuggerDisplay("Pager {Name}: page {Page} of {PageCount}")]
public sealed partial class Pager : IGenerated
{
    /// <summary>Signals each page the user goes to.</summary>
    private readonly Signal<int> _pageChanged = new();

    /// <summary>The current page, from 1.</summary>
    private int _page = 1;

    /// <summary>Gets or sets the number of pages, at least 1.</summary>
    [Range(1, int.MaxValue)]
    public int PageCount
    {
        get;
        set
        {
            if (SetLayout(ref field, Math.Max(1, value)))
            {
                _ = SetValue(ref _page, Math.Min(_page, field), nameof(Page));
            }
        }
    } = 1;

    /// <summary>Gets or sets the current page, from 1 to <see cref="PageCount"/>. Setting it from code signals nothing.</summary>
    [Range(1, int.MaxValue)]
    public int Page
    {
        get => _page;
        set => SetPaint(ref _page, Math.Clamp(value, 1, PageCount));
    }

    /// <summary>Gets or sets what is paged, for screen readers, such as "Search results".</summary>
    [System.ComponentModel.Localizable(true)]
    public string Text
    {
        get;
        set => SetPaint(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets the pages the user goes to.</summary>
    public IObservable<int> PageChanged => _pageChanged;

    /// <summary>Gets the text of the page numbers shown, kept so frames make no strings.</summary>
    public Painting.NumberTexts PageTexts { get; } = new(PagerSlots.Most);

    /// <summary>Gets or sets the slot under the pointer, counted from the previous arrow, or -1 for none.</summary>
    [System.ComponentModel.Browsable(false)]
    public int HoverSlot { get; set; } = -1;

    /// <summary>Goes to a page as the user would, and signals when the page changed.</summary>
    /// <param name="page">The page, kept from 1 to <see cref="PageCount"/>.</param>
    public void GoTo(int page)
    {
        if (!IsEnabled || !SetPaint(ref _page, Math.Clamp(page, 1, PageCount), nameof(Page)))
        {
            return;
        }

        _pageChanged.OnNext(_page);
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Release() => _pageChanged.CompleteAndDispose();
}
