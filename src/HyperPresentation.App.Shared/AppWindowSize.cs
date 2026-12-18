// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.App.Description;

/// <summary>How the main window opens, in device independent pixels; 0 leaves a size to the system.</summary>
/// <param name="width">The width.</param>
/// <param name="height">The height.</param>
/// <param name="minimumWidth">The least width.</param>
/// <param name="minimumHeight">The least height.</param>
[DebuggerDisplay("AppWindowSize: {Width} x {Height}")]
public sealed class AppWindowSize(int width, int height, int minimumWidth, int minimumHeight)
{
    /// <summary>Gets the width.</summary>
    public int Width => width;

    /// <summary>Gets the height.</summary>
    public int Height => height;

    /// <summary>Gets the least width.</summary>
    public int MinimumWidth => minimumWidth;

    /// <summary>Gets the least height.</summary>
    public int MinimumHeight => minimumHeight;
}
