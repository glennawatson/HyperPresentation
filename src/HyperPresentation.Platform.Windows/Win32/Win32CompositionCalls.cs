// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>The input context calls a composition is read with, so it can be read where no input method composes.</summary>
/// <param name="GetContext">Gets a window's input context, or zero.</param>
/// <param name="Read">Reads part of the composition.</param>
/// <param name="Release">Releases the input context.</param>
[SupportedOSPlatform("windows")]
internal sealed record Win32CompositionCalls(Func<nint, nint> GetContext, Win32CompositionReader Read, Func<nint, nint, int> Release);
