// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Declarative;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A picture, fitted inside its box without stretching and never drawn larger than its pixels, so it stays sharp.
/// Its pixels go to the render backend once, and again only when the picture or the backend changes.
/// </summary>
[GeneratedElement(ElementShape.Plain)]
[DebuggerDisplay("ImageView {Name}: {Description}")]
public sealed partial class ImageView
{
    /// <summary>Gets or sets the picture, or <see langword="null"/> for none.</summary>
    public ImagePixels? Image
    {
        get;
        set
        {
            if (Video is not null)
            {
                ReleaseVideo();
                Invalidate(true);
            }

            _ = SetLayout(ref field, value);
        }
    }

    /// <summary>Gets or sets what the picture shows, which screen readers speak; empty marks a picture as decoration.</summary>
    [DisplayText]
    public string Description
    {
        get;
        set => SetPaint(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets the backend surface holding the picture.</summary>
    public IRenderSurface? Surface { get; internal set; }

    /// <summary>Gets the picture the surface holds.</summary>
    public ImagePixels? SurfaceImage { get; internal set; }

    /// <summary>Gets the backend the surface was made by.</summary>
    public IRenderSurfaceFactory? SurfaceMaker { get; internal set; }

    /// <summary>Gets the video displayed over the still picture.</summary>
    public VideoPresentation? Video { get; internal set; }

    /// <summary>Gets the size used to lay out the current video.</summary>
    public SurfaceSize VideoSize { get; internal set; }

    /// <summary>Stops playback and releases its picture.</summary>
    public void ReleaseVideo()
    {
        Video?.Dispose();
        Video = null;
        VideoSize = default;
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        ReleaseVideo();
        Surface?.Dispose();
        Surface = null;
    }
}
