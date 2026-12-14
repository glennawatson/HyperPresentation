// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>What the window system offers, and how the app shows its window.</summary>
/// <param name="FilePicker">Whether it has a file chooser.</param>
/// <param name="ColorChooser">Whether it has a colour chooser.</param>
/// <param name="Clipboard">The text on its clipboard.</param>
/// <param name="Runs">Whether the app runs the window's loop rather than pumping it.</param>
/// <param name="Canvas">The canvas the app adds: none, one, or one that scrolls.</param>
/// <param name="Bound">How the window is shown: on its own, bound to a view model, or with a binding that fails.</param>
internal sealed record Offers(bool FilePicker, bool ColorChooser, string? Clipboard, bool Runs, int Canvas, int Bound);
