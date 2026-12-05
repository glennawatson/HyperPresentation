// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperUI.Controls.Elements;
using HyperUI.Controls.Painting;
using HyperUI.Controls.Theming;
using HyperUI.Text;

namespace HyperUI.Controls.Tests;

/// <summary>Builds a window of every element and draws it with real text, so the whole set can be looked at in one picture.</summary>
internal static class ElementsGallery
{
    /// <summary>Builds the window.</summary>
    /// <returns>The window's tree.</returns>
    internal static Column Build()
    {
        var left = new Column { Grow = 1 };
        left.Add(new Label { Text = "Every element", Kind = LabelKind.Heading });
        left.Add(new InfoBar { Kind = InfoKind.Success, Title = "Saved", Message = "Your settings are kept." });
        left.Add(new InfoBar { Kind = InfoKind.Warning, Title = "Offline", Message = "Changes sync later.", IsClosable = false });
        left.Add(new Switch { Text = "Dark colours", IsOn = true });
        left.Add(new Switch { Text = "Sounds" });
        left.Add(new Link { Text = "Learn more about comfort settings" });
        var busy = new Row();
        busy.Add(new BusyIndicator { Text = "Loading" });
        busy.Add(new Label { Text = "Loading pages", Kind = LabelKind.Hint });
        left.Add(busy);
        var buttons = new Row();
        buttons.Add(new Spacer());
        buttons.Add(new Button { Text = "Cancel" });
        buttons.Add(new Button { Text = "Apply", IsDefault = true });
        left.Add(buttons);
        var window = new Column { Padding = 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 };
        window.Add(left);
        return window;
    }

    /// <summary>Draws the window into a frame and writes it as a picture beside the test binaries.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="palette">The colours.</param>
    /// <param name="file">The picture's file name.</param>
    /// <returns>The host, laid out and drawn.</returns>
    internal static ElementHost Draw(CpuFrame frame, ControlPalette palette, string file)
    {
        var text = new FontTextPainter(frame.Backend.Surfaces);
        var look = new ControlLook(palette, ControlMetrics.Default, frame.Shapes, text);
        var host = ElementHost.Attach(Build(), look);
        var size = frame.Backend.Size;
        host.Resize(new(0, 0, size.Width, size.Height));
        using (var pass = frame.Backend.BeginFrame())
        {
            pass.Clear(palette.Window.Background);
            ElementPainter.Paint(pass, host);
        }

        PngFile.Write(Path.Combine(AppContext.BaseDirectory, file), frame.Backend.FramePixels, size.Width, size.Height);
        return host;
    }
}
