// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>A kind of change to a seed project.</summary>
internal enum MutationKind
{
    /// <summary>Gives a property another value.</summary>
    Replace = 0,

    /// <summary>Removes a property or item.</summary>
    Remove = 1,

    /// <summary>Gives a property another name.</summary>
    RenameKey = 2,

    /// <summary>Adds a property or item.</summary>
    Add = 3,

    /// <summary>Cuts part of a layout's text.</summary>
    CutText = 4,

    /// <summary>Copies part of a layout's text elsewhere in it.</summary>
    CopyText = 5,

    /// <summary>Inserts punctuation into a layout's text.</summary>
    InsertText = 6,

    /// <summary>Removes a line of C#.</summary>
    CutSource = 7,

    /// <summary>Compiles the layouts against another project's C#.</summary>
    OtherSources = 8,

    /// <summary>Names another translation method.</summary>
    Translate = 9,

    /// <summary>Moves a layout file.</summary>
    Rename = 10,

    /// <summary>Adds another project's layout file.</summary>
    AddFile = 11,

    /// <summary>Writes a letter of a property name as an escape.</summary>
    EscapeName = 12,

    /// <summary>Starts a layout with a byte order mark.</summary>
    ByteOrderMark = 13,

    /// <summary>Makes a layout file the compiler cannot read.</summary>
    Unreadable = 14,
}
