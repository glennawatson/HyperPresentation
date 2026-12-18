// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.App.Description;

/// <summary>What macOS shows people when it asks them to allow a thing.</summary>
/// <param name="permission">The permission.</param>
/// <param name="text">Why the app asks.</param>
[DebuggerDisplay("AppUsage: {Permission}")]
public sealed class AppUsage(string permission, string text)
{
    /// <summary>Gets the permission.</summary>
    public string Permission => permission;

    /// <summary>Gets why the app asks.</summary>
    public string Text => text;
}
