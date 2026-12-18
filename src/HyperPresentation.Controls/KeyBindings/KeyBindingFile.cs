// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Diagnostics;

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>The contents of a <c>.key.json</c> file: a version and the entries.</summary>
/// <param name="Version">The version of the file's format; <see cref="KeyBindingJson.CurrentVersion"/> is the one written.</param>
/// <param name="Entries">The entries, in the order they are written.</param>
[DebuggerDisplay("KeyBindingFile: version {Version}, {Entries.Length} entries")]
public sealed record KeyBindingFile(int Version, ImmutableArray<KeyBindingEntry> Entries)
{
    /// <summary>Makes a file of the current version.</summary>
    /// <param name="entries">The entries.</param>
    /// <returns>The file.</returns>
    public static KeyBindingFile Create(ImmutableArray<KeyBindingEntry> entries) => new(KeyBindingJson.CurrentVersion, entries);
}
