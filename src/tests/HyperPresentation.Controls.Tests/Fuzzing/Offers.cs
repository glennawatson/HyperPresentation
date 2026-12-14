// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>What the window system offers.</summary>
/// <param name="FilePicker">Whether it has a file chooser.</param>
/// <param name="ColorChooser">Whether it has a colour chooser.</param>
/// <param name="Clipboard">The text on its clipboard.</param>
internal sealed record Offers(bool FilePicker, bool ColorChooser, string? Clipboard);
