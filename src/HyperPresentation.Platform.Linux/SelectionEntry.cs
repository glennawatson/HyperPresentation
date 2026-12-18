// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Platform.Linux;

/// <summary>One kind of data a selection or a drag can hand over.</summary>
/// <param name="Type">The MIME type.</param>
/// <param name="Data">The bytes.</param>
[DebuggerDisplay("{Type}: {Data.Length} bytes")]
public sealed record SelectionEntry(string Type, byte[] Data);
