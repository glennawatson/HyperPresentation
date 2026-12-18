// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Windowing.Windows;

/// <summary>Files the user dropped on a window, and where they let go of them.</summary>
/// <param name="Paths">The paths of the files.</param>
/// <param name="Position">Where in the drawing area the files were dropped.</param>
[DebuggerDisplay("DroppedFiles: {Paths.Length} at {Position}")]
public sealed record DroppedFiles(string[] Paths, DropPosition Position);
