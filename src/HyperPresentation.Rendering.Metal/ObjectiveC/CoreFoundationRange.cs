// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace HyperPresentation.Rendering.Metal.ObjectiveC;

/// <summary>Core Foundation's <c>CFRange</c>: a start and a length, each a <c>CFIndex</c>, which is 64 bits wide on every Mac.</summary>
/// <param name="Location">The first index.</param>
/// <param name="Length">The number of items.</param>
[StructLayout(LayoutKind.Sequential)]
[DebuggerDisplay("CoreFoundationRange: {Location} + {Length}")]
public readonly record struct CoreFoundationRange(long Location, long Length);
