// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>One additional file of a seed project.</summary>
/// <param name="Path">The file's path.</param>
/// <param name="Text">The file's text, or <see langword="null"/> for a file the compiler cannot read.</param>
internal sealed record SeedFile(string Path, string? Text);
