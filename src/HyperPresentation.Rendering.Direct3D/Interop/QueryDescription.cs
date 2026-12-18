// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace HyperPresentation.Rendering.Direct3D.Interop;

/// <summary>D3D11_QUERY_DESC, in the field order and layout of the C structure.</summary>
/// <param name="Query">The kind of query, 0 for an event query that reports when the GPU has run every command before it.</param>
/// <param name="MiscFlags">The miscellaneous flags.</param>
[DebuggerDisplay("{ToString(),nq}")]
[StructLayout(LayoutKind.Sequential)]
public readonly record struct QueryDescription(uint Query, uint MiscFlags);
