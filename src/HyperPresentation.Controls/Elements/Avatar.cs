// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Declarative;
using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A person or account shown as a circle: their picture, or without one the initials of their name on a colour picked from the
/// name, so the same name always has the same colour.
/// </summary>
[GeneratedElement(ElementShape.Plain)]
[DebuggerDisplay("Avatar {Name}: {Text}")]
public sealed partial class Avatar
{
    /// <summary>Gets or sets the person's name, which gives the initials and the name a screen reader speaks.</summary>
    [DisplayText]
    public string Text
    {
        get;
        set
        {
            if (SetPaint(ref field, value ?? string.Empty))
            {
                Initials = Painting.TokenPainter.Initials(field);
            }
        }
    } = string.Empty;

    /// <summary>Gets or sets the person's picture, or <see langword="null"/> to show their initials.</summary>
    public ImagePixels? Image
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets the initials of the name, worked out once each time the name changes.</summary>
    public string Initials { get; private set; } = string.Empty;

    /// <summary>Gets the surface holding the picture on the backend.</summary>
    public IRenderSurface? Surface { get; internal set; }

    /// <summary>Gets the picture the surface holds.</summary>
    public ImagePixels? SurfaceImage { get; internal set; }

    /// <summary>Gets the backend the surface was made on.</summary>
    public IRenderSurfaceFactory? SurfaceMaker { get; internal set; }

    /// <summary>Lets go of the picture's surface once the element is disposed.</summary>
    private void Release()
    {
        Surface?.Dispose();
        Surface = null;
    }
}
