// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Linux.DBus;

/// <summary>Answers the calls to an object path, and optionally to every path under it.</summary>
/// <param name="Path">The object path.</param>
/// <param name="ChildPaths">Whether calls to the paths under it come here too.</param>
/// <param name="Handle">Answers one call, before it returns; the call's message is disposed after it.</param>
[System.Diagnostics.DebuggerDisplay("DBusMethodHandler: {Path}")]
public sealed record DBusMethodHandler(string Path, bool ChildPaths, Action<DBusRequest> Handle)
{
    /// <summary>Gets whether the handler answers calls to a path.</summary>
    /// <param name="path">The path a call names.</param>
    /// <returns><see langword="true"/> when the handler answers it.</returns>
    public bool Serves(string path) =>
        path == Path || (ChildPaths && path.Length > Path.Length && path[Path.Length] == '/' && path.StartsWith(Path, StringComparison.Ordinal));
}
