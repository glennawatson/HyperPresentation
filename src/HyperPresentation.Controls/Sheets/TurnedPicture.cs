// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Sheets;

/// <summary>A picture to write into a surface the way a turned sheet shows it.</summary>
/// <param name="Image">The picture.</param>
/// <param name="Rotation">How the sheet is turned.</param>
[DebuggerDisplay("TurnedPicture: {Image} {Rotation}")]
internal readonly record struct TurnedPicture(ImagePixels Image, SheetRotation Rotation);
