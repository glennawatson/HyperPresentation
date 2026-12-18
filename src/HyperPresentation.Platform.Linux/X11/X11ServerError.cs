// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>What an X server says about a request it refused.</summary>
/// <param name="ErrorCode">The Xlib error code, such as 3 for a window that does not exist.</param>
/// <param name="RequestCode">The major code of the request.</param>
/// <param name="MinorCode">The minor code of the request, for an extension.</param>
/// <param name="ResourceId">The id of the resource the request named.</param>
/// <param name="Serial">The serial number of the request.</param>
[DebuggerDisplay("X11ServerError: error {ErrorCode}, request {RequestCode}.{MinorCode}, resource {ResourceId}")]
public readonly record struct X11ServerError(byte ErrorCode, byte RequestCode, byte MinorCode, ulong ResourceId, ulong Serial);
