// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Icons;

/// <summary>What baking one icon gave.</summary>
/// <param name="Status">How it went.</param>
/// <param name="Bytes">The baked bytes for a baked icon, and none for any other.</param>
/// <param name="Message">What went wrong for an icon that was not baked, and empty for a baked one.</param>
[DebuggerDisplay("BakeResult: {Status} {Message}")]
public sealed record BakeResult(BakeStatus Status, byte[] Bytes, string Message)
{
    /// <summary>Makes the result of an icon that could not be baked.</summary>
    /// <param name="status">How it went.</param>
    /// <param name="message">What went wrong.</param>
    /// <returns>The result.</returns>
    public static BakeResult Failed(BakeStatus status, string message) => new(status, [], message);
}
