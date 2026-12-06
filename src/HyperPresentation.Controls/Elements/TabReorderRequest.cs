// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>A proposed tab move. The owner may accept it or leave the order unchanged.</summary>
/// <param name="Page">The page being moved.</param>
/// <param name="FromIndex">Its current zero-based index.</param>
/// <param name="ToIndex">Its proposed zero-based index after the move.</param>
[DebuggerDisplay("TabReorderRequest {FromIndex} to {ToIndex}")]
public readonly record struct TabReorderRequest(TabPage Page, int FromIndex, int ToIndex);
