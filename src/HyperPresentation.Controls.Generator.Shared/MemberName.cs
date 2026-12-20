// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>The name of an element's member as the layout writes it, and its place.</summary>
/// <param name="Name">The name.</param>
/// <param name="Span">The name's place in the file.</param>
internal readonly record struct MemberName(string Name, TextSpan Span);
