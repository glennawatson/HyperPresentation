// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text.Tests;

/// <summary>Describes the private dictionary of one font dictionary in a built CFF font.</summary>
/// <param name="DefaultWidth">The default glyph width.</param>
/// <param name="NominalWidth">The nominal glyph width.</param>
/// <param name="LocalSubrs">The local subroutines; none leaves the Subrs operator out.</param>
internal sealed record CffPrivateSpec(int DefaultWidth, int NominalWidth, byte[][] LocalSubrs);
