// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>One place of a text field's mask: a character the user types, or a literal the mask writes itself.</summary>
/// <param name="Kind">What the place takes.</param>
/// <param name="Literal">The character a literal place always holds.</param>
[DebuggerDisplay("MaskSlot: {Kind} {Literal}")]
internal readonly record struct MaskSlot(MaskSlotKind Kind, char Literal);
