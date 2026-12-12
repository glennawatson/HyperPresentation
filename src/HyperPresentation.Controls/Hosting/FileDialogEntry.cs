// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Hosting;

/// <summary>One folder or file listed by a drawn file chooser.</summary>
/// <param name="Label">The display label, ending with a slash for a folder.</param>
/// <param name="FullPath">The full path on disk.</param>
/// <param name="IsDirectory">Whether the entry is a directory.</param>
internal readonly record struct FileDialogEntry(string Label, string FullPath, bool IsDirectory);
