// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Diagnostics;

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>What a lenient read found.</summary>
/// <param name="File">The entries that could be read.</param>
/// <param name="Errors">The problems found, each with its line and action; empty when the file was clean.</param>
[DebuggerDisplay("KeyBindingRead: {File.Entries.Length} entries, {Errors.Length} problems")]
public sealed record KeyBindingRead(KeyBindingFile File, ImmutableArray<KeyBindingError> Errors);
