// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Sheets;

/// <summary>What a drag with the main button does on a sheet view.</summary>
public enum SheetPointerMode
{
    /// <summary>The drag grabs the sheets and moves them, as a hand tool does.</summary>
    Pan = 0,

    /// <summary>The drag chooses a span over the sheets from where it starts to where it is, such as text to select or an area to zoom to.</summary>
    Choose = 1,
}
