// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>The members of one entry as the reader finds them.</summary>
/// <remarks>Internal: scratch state used only inside the file reader, which KeyBindingJson wraps.</remarks>
internal sealed class EntryFields
{
    /// <summary>Gets or sets the action's id.</summary>
    internal string? Action { get; set; }

    /// <summary>Gets or sets the chords.</summary>
    internal ImmutableArray<KeyChord>? Chords { get; set; }

    /// <summary>Gets or sets the label.</summary>
    internal string? Label { get; set; }

    /// <summary>Gets or sets the category.</summary>
    internal string? Category { get; set; }

    /// <summary>Gets or sets the description.</summary>
    internal string? Description { get; set; }

    /// <summary>Gets or sets the scope.</summary>
    internal string? Scope { get; set; }
}
