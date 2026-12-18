// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Icons.Generator;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Icons.Baking.Generator;

/// <summary>
/// The icon generator of a library that several end points share: it registers each screen with the icons of every format the build
/// baked, and the window that shows the screen takes the one its back end reads. The compiler loads generators by <see cref="IIncrementalGenerator"/>.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class SharedIconGenerator : IIncrementalGenerator
{
    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Initialize(IncrementalGeneratorInitializationContext context) => IconPipeline.RegisterShared(context);
}
