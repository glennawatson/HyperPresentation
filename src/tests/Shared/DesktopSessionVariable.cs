// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing;

/// <summary>An environment variable the code under test reads to find the desktop session, and the value that points at nothing.</summary>
/// <param name="Name">The name of the variable.</param>
/// <param name="NoSessionValue">The value that names no session, or <see langword="null"/> to remove the variable.</param>
/// <param name="IsGraphics">Whether the variable names the display server, which a headless session leaves alone because the run vouches for it.</param>
internal sealed record DesktopSessionVariable(string Name, string? NoSessionValue, bool IsGraphics);
