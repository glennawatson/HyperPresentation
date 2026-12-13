// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator;

/// <summary>What one interaction of a layout writes.</summary>
/// <param name="Bind">The interaction's view model member or path, or <see langword="null"/>.</param>
/// <param name="View">The class of the one view to show, or empty to pick by type.</param>
/// <param name="DialogModel">The view model class to build from the input, or <see langword="null"/>.</param>
/// <param name="Method">The static method that answers, or <see langword="null"/>.</param>
/// <param name="Clipboard">The clipboard action, <c>copy</c> or <c>paste</c>, or <see langword="null"/>.</param>
/// <param name="Files">The file chooser's settings, or <see langword="null"/> when the interaction does not ask for it.</param>
/// <param name="Window">Whether the view opens in a window of its own rather than as a dialog, as written, or <see langword="null"/> when not.</param>
internal sealed record InteractionOptions(WrittenValue? Bind, string View, WrittenValue? DialogModel, WrittenValue? Method, WrittenValue? Clipboard, FileChooserOptions? Files, WrittenValue? Window);
