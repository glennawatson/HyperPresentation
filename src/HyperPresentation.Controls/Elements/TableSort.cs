// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>The order a user asked a table for by clicking a column's heading.</summary>
/// <param name="Column">The column.</param>
/// <param name="Descending">Whether the order runs from the largest down.</param>
[DebuggerDisplay("TableSort {Column} {Descending}")]
public readonly record struct TableSort(int Column, bool Descending);
