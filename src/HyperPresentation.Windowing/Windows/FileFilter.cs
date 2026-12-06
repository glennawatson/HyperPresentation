// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Windowing.Windows;

/// <summary>A kind of file a chooser offers, such as "PDF documents" with the pattern "*.pdf".</summary>
/// <param name="Name">The name the chooser shows.</param>
/// <param name="Patterns">The file name patterns, such as "*.pdf".</param>
[DebuggerDisplay("FileFilter {Name}")]
public sealed record FileFilter(string Name, IReadOnlyList<string> Patterns);
