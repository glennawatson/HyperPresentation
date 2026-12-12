// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Hosting;

/// <summary>One callback waiting to run on a window's thread.</summary>
/// <param name="Callback">The callback.</param>
/// <param name="State">The state handed to it.</param>
[DebuggerDisplay("PostedWork: {Callback.Method.Name}")]
public readonly record struct PostedWork(SendOrPostCallback Callback, object? State);
