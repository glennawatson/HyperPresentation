// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Icons.Generator;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Platform.Windows.Generator;

/// <summary>The icon generator of the Windows end point, which registers the icons baked for Direct3D 12. The compiler loads generators by <see cref="IIncrementalGenerator"/>.</summary>
[Generator(LanguageNames.CSharp)]
public sealed class WindowsIconGenerator : IIncrementalGenerator
{
    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Initialize(IncrementalGeneratorInitializationContext context) => IconPipeline.Register(context, BakeTarget.Direct3D12);
}
