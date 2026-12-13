// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>The file chooser settings an interaction's <c>files</c> writes.</summary>
/// <param name="Span">The settings' place.</param>
/// <param name="IsObject">Whether the settings are an object, as they must be.</param>
/// <param name="Title">The chooser's title.</param>
/// <param name="Multiple">Whether several files can be chosen.</param>
/// <param name="Folders">Whether folders are chosen.</param>
/// <param name="Save">Whether the chooser saves.</param>
/// <param name="Filters">The C# initializer of the request's kinds of file, or empty for none.</param>
internal sealed record FileChooserOptions(TextSpan Span, bool IsObject, string Title, bool Multiple, bool Folders, bool Save, string Filters);
