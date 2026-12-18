// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Platform.Linux.Accessibility.AtSpi;

/// <summary>An object on the accessibility bus.</summary>
/// <param name="BusName">The unique name of the connection that serves it.</param>
/// <param name="Path">The object's path.</param>
[DebuggerDisplay("AtSpiReference: {BusName} {Path}")]
public sealed record AtSpiReference(string BusName, string Path);
