// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.App.Description;

/// <summary>A kind of file the app opens.</summary>
[DebuggerDisplay("AppFileType: {Name} {MediaType}")]
public sealed class AppFileType
{
    /// <summary>Gets or sets what people see the kind called.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Gets or sets the extensions, each with its dot.</summary>
    public string[] Extensions { get; init; } = [];

    /// <summary>Gets or sets the media type, such as <c>application/x-example</c>.</summary>
    public string MediaType { get; init; } = string.Empty;

    /// <summary>Gets or sets a value indicating whether the app also writes such files.</summary>
    public bool Edits { get; init; }
}
