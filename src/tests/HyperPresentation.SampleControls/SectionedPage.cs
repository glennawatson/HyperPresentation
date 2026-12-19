// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Diagnostics;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.SampleControls;

/// <summary>A page with a place for a header, sections that run down and actions along its foot: a control with named places for elements.</summary>
[DebuggerDisplay("SectionedPage {Name}: {Sections.Children.Count} sections")]
public sealed partial class SectionedPage : IGenerated, IComposedControl
{
    /// <summary>The row that holds the header.</summary>
    private readonly Row _top = new();

    /// <summary>The element in the header's place.</summary>
    private IElement? _header;

    /// <summary>Initializes a new instance of the <see cref="SectionedPage"/> class.</summary>
    public SectionedPage()
    {
        Add(_top);
        Add(Sections);
        Add(Actions);
    }

    /// <summary>Gets or sets the element at the top, or <see langword="null"/> for none.</summary>
    public IElement? Header
    {
        get => _header;
        set => Panels.Swap(_top, ref _header, value);
    }

    /// <summary>Gets the panel that holds the sections.</summary>
    public Column Sections { get; } = new() { Grow = 1 };

    /// <summary>Gets the row that holds the actions.</summary>
    public Row Actions { get; } = new();

    /// <summary>Gets the levels the page shows elsewhere, which it only lists.</summary>
    public Collection<LevelPicker> Levels { get; } = [];
}
