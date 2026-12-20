// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// A layout of the compilation as its head names it, in plain values so the build can cache the list of them: the file, the class
/// it builds and the metadata name of the view model it binds. Item, content and dialog bindings pick other layouts' views from it.
/// </summary>
/// <param name="Path">The layout file's path.</param>
/// <param name="ClassName">The class's full name, as written in the layout.</param>
/// <param name="ViewModel">The view model's metadata name, or empty when the layout binds nothing.</param>
[DebuggerDisplay("LayoutView: {ClassName}")]
internal sealed record LayoutView(string Path, string ClassName, string ViewModel);
