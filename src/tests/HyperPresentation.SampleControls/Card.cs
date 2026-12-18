// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;

namespace HyperPresentation.SampleControls;

/// <summary>A heading above whatever the layout puts in it: a container control built from built-in ones.</summary>
[DebuggerDisplay("Card {Name}: {Heading}")]
public sealed partial class Card : IGenerated, IPanel
{
    /// <summary>The heading, the card's first child.</summary>
    private readonly Label _heading = new() { Kind = LabelKind.Heading, IsVisible = false };

    /// <summary>Initializes a new instance of the <see cref="Card"/> class.</summary>
    public Card() => Add(_heading);

    /// <summary>Gets or sets the heading; an empty one shows none.</summary>
    [Localizable(true)]
    [StringLength(40)]
    public string Heading
    {
        get => _heading.Text;
        set
        {
            _heading.Text = value;
            _heading.IsVisible = _heading.Text.Length > 0;
        }
    }
}
