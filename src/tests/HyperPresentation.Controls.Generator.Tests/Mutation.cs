// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>One change to a seed project. The numbers choose what it changes and to what, wrapping around what there is.</summary>
/// <param name="Kind">The kind of change.</param>
/// <param name="File">Which file.</param>
/// <param name="Node">Which object, array, line or place.</param>
/// <param name="Member">Which property, item or length.</param>
/// <param name="Value">Which new value, name or source.</param>
internal sealed record Mutation(MutationKind Kind, int File, int Node, int Member, int Value);
