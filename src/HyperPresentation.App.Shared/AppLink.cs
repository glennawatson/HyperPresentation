// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.App.Description;

/// <summary>A link scheme the app opens.</summary>
[DebuggerDisplay("AppLink: {Scheme}")]
public sealed class AppLink
{
    /// <summary>Gets or sets the scheme, without its colon.</summary>
    public string Scheme { get; init; } = string.Empty;

    /// <summary>Gets or sets what people see such links called.</summary>
    public string Name { get; init; } = string.Empty;
}
