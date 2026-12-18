// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Draws a driver's frame over a cleared window, so a pixel that stopped being drawn shows the window again.</summary>
internal static class ElementDriverExtensions
{
    /// <summary>Adds the clearing draw to a driver.</summary>
    /// <param name="driver">The driver.</param>
    extension(ElementDriver driver)
    {
        /// <summary>Lays the tree out, clears the frame to the window's colour, and draws it.</summary>
        internal void Repaint()
        {
            driver.Layout();
            using var pass = driver.Frame.Backend.BeginFrame();
            pass.Clear(driver.Host.Look.Palette.Window.Background);
            ElementPainter.Paint(pass, driver.Host);
        }
    }
}
