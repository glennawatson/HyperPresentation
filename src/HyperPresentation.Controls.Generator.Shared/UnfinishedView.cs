// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// The class of a layout with an error. It is declared with the hooks its hand-written half completes and nothing else, so that
/// half still compiles and the build goes on to the analyzer, which reports the error at its place in the layout.
/// </summary>
/// <param name="Layout">The layout's file name.</param>
/// <param name="Namespace">The class's namespace, or empty.</param>
/// <param name="ClassName">The class's name.</param>
/// <param name="BuiltHook">The declaration of the hook called once the tree is built, or empty when the class does not write it.</param>
/// <param name="BoundHook">The declaration of the hook called once the bindings are made, or empty when the class does not write it.</param>
[DebuggerDisplay("UnfinishedView: {FullName}")]
internal sealed record UnfinishedView(string Layout, string Namespace, string ClassName, string BuiltHook, string BoundHook)
{
    /// <summary>Gets the class's name with its namespace.</summary>
    internal string FullName => Namespace.Length == 0 ? ClassName : $"{Namespace}.{ClassName}";
}
