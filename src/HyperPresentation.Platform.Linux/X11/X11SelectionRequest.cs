// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>An application's request for the contents of a selection such as the clipboard, as the X server reports it (SelectionRequest).</summary>
/// <param name="Requestor">The window of the application that asks.</param>
/// <param name="Selection">The atom of the selection asked for.</param>
/// <param name="Target">The atom of the format asked for.</param>
/// <param name="Property">The property on the requestor to write the answer into, or 0 for an old application that names none.</param>
/// <param name="Time">The server time of the request.</param>
[DebuggerDisplay("X11SelectionRequest: window {Requestor}, target {Target}")]
public readonly record struct X11SelectionRequest(long Requestor, long Selection, long Target, long Property, long Time);
