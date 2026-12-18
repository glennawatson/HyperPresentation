// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Generator;

/// <summary>The file of one element's fluent methods, as plain values so the build can cache it.</summary>
/// <param name="HintName">The file's name.</param>
/// <param name="Source">The source.</param>
[DebuggerDisplay("FluentModel: {HintName}")]
internal sealed record FluentModel(string HintName, string Source);
