// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>Where the next word of a <see cref="RichLabel"/> goes while its words are placed.</summary>
/// <param name="X">The x on the line.</param>
/// <param name="Line">The line, from 0.</param>
/// <param name="Widest">The widest line so far, without the spaces at its end.</param>
[DebuggerDisplay("RichPlace: {X} on line {Line}")]
internal readonly record struct RichPlace(double X, int Line, double Widest);
