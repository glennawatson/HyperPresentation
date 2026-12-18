// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>A call that does <c>recvmsg</c>, so a test can stand in for it.</summary>
/// <param name="socket">The socket descriptor.</param>
/// <param name="message">The msghdr, which receives the data and any file descriptors sent with it.</param>
/// <param name="flags">The flags.</param>
/// <returns>The bytes received, 0 when the peer closed, or -1 on failure.</returns>
/// <remarks>Internal: it is a test seam that must be given the real msghdr.</remarks>
internal delegate nint ReceiveMessageCall(int socket, Span<byte> message, int flags);
