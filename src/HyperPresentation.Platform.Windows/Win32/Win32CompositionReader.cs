// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>Reads part of an input context's composition, as <c>ImmGetCompositionString</c> does.</summary>
/// <param name="context">The input context.</param>
/// <param name="index">The part to read.</param>
/// <param name="buffer">Receives the value, or empty to ask for its size.</param>
/// <param name="bytes">The buffer's size.</param>
/// <returns>The bytes written or needed, the cursor, or a negative error.</returns>
internal delegate int Win32CompositionReader(nint context, uint index, Span<byte> buffer, uint bytes);
