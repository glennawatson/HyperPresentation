// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A picture, fitted inside its box without stretching and never drawn larger than its pixels, so it stays sharp.
/// Its pixels go to the render backend once, and again only when the picture or the backend changes.
/// </summary>
[DebuggerDisplay("ImageView {Name}: {Description}")]
public sealed partial class ImageView : IGenerated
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
    [System.ComponentModel.Localizable(true)]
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

    /// <summary>
    /// Gets or sets a picture that changes, such as video an app decodes itself, shown in place of <see cref="Image"/>; the view copies
    /// its latest picture now and each time <see cref="FrameVersion"/> changes. <see langword="null"/> shows none.
    /// </summary>
    public IFrameSource? Frames
    {
        get;
        set
        {
            if (ReferenceEquals(field, value))
            {
                return;
            }

            field = value;
            ReleaseVideo();
            ShowFrame();
            Invalidate(true);
            ElementState.RaisePropertyChanged(this, nameof(Frames));
        }
    }

    /// <summary>Gets or sets a number that changes with each new picture of <see cref="Frames"/>, which makes the view copy it.</summary>
    public int FrameVersion
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            ShowFrame();
            ElementState.RaisePropertyChanged(this, nameof(FrameVersion));
        }
    }

    /// <summary>Gets or sets the size used to lay out the current video.</summary>
    /// <remarks>Internal: the video sets it as it plays, and a public setting would let a layout file set it.</remarks>
    internal SurfaceSize VideoSize { get; set; }

    /// <summary>Stops playback and releases its picture.</summary>
    public void ReleaseVideo()
    {
        Video?.Dispose();
        Video = null;
        VideoSize = default;
    }

    /// <summary>Copies the latest picture of <see cref="Frames"/>, laying the view out again when the picture's size changes.</summary>
    private void ShowFrame()
    {
        if (Frames is not { } frames)
        {
            return;
        }

        // A frame source draws on the next paint the view asks for, so the presentation needs no frame request of its own.
        Video ??= new VideoPresentation(static () => { });
        if (!Video.Publish(frames))
        {
            return;
        }

        var size = Video.Size;
        var resized = size != VideoSize;
        VideoSize = size;
        Invalidate(resized);
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        ReleaseVideo();
        Surface?.Dispose();
        Surface = null;
    }
}
