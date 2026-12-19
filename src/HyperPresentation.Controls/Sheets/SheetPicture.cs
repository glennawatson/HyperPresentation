// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Controls.Sheets;

/// <summary>A mark's picture as a render backend holds it.</summary>
/// <param name="Image">The picture.</param>
/// <param name="Maker">The backend's surfaces, which made this one.</param>
/// <param name="Surface">The surface holding it.</param>
/// <param name="Rotation">How the picture in the surface is turned.</param>
[DebuggerDisplay("SheetPicture: {Image}")]
internal sealed record SheetPicture(ImagePixels Image, IRenderSurfaceFactory Maker, IRenderSurface Surface, SheetRotation Rotation);
